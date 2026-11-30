using System;
using Games.Core.Auth;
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
            _lagFill = Bar(root, "HpLag", Spec.HpLag, Spec.HpBar);
            _hpFill = Bar(root, "Hp", Spec.HpFill, Spec.HpBar);
            Hu.Nine(root, "ExpTrough", Spec.Trough, Spec.ExpTroughSlice, Spec.ExpTrough);
            _expFill = Bar(root, "Exp", Spec.ExpFill, Spec.ExpBar);
            _hpText = Hu.Txt(root, "HpText", "", Spec.BarTextSize, Color.white, true, TextAnchor.MiddleCenter, Spec.HpText, Edge.TL, Spec.BarTextOutline, Color.black);
            _expText = Hu.Txt(root, "ExpText", "", Spec.BarTextSize, Color.white, true, TextAnchor.MiddleCenter, Spec.ExpText, Edge.TL, Spec.BarTextOutline, Color.black);
            Hu.Img(root, "PortraitBg", Spec.PortraitBg, Spec.PortraitBgRect);
            Image mask = UiKit.Image("Portrait", root, Color.white, UiKit.Circle);
            Hu.Put(mask.rectTransform, Spec.PortraitMask);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            mask.raycastTarget = false;
            _portrait = mask.rectTransform;
            _fallback = Hu.Img(_portrait, "Fallback", Spec.Fallback, Spec.FallbackRect);
            Hu.Img(root, "Ring", Spec.Ring, Spec.RingRect);
            Hu.Img(root, "LevelBadge", Spec.LevelBadge, Spec.LevelBadgeRect);
            _levelText = Hu.Txt(root, "Level", "", Spec.LevelSize, Color.white, true, TextAnchor.MiddleCenter, Spec.LevelText, Edge.TL, HudFontSpec.Outline, Color.black);
            if (Hu.Art != null && Hu.Art.title != null) _levelText.font = Hu.Art.title;
            _nameText = Hu.Txt(root, "Name", "", Spec.NameSize, Color.white, true, TextAnchor.MiddleLeft, Spec.NameText, Edge.TL, HudFontSpec.Outline, Color.black);
            _broken = Hu.Img(root, "Broken", Spec.Broken, Spec.BrokenRect);
            _broken.gameObject.SetActive(false);

            Image hit = Hu.Hit(root, "Tap", Spec.Tap);
            Hu.Click(hit, open);
        }

        static Image Bar(RectTransform root, string name, string key, Rect r)
        {
            Image img = Hu.Img(root, name, key, r);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            return img;
        }

        public void Show(CharacterRecord c, CharacterOptionSet options, HudState s)
        {
            _nameText.text = c != null ? c.name : "";
            _levelText.text = c != null ? c.level.ToString() : "";
            float hp = s.MaxHp > 0 ? Mathf.Clamp01((float)s.Hp / s.MaxHp) : 0;
            _hpFill.fillAmount = hp;
            _lagFill.fillAmount = hp;
            _hpText.text = $"{s.Hp}/{s.MaxHp}";
            _expFill.fillAmount = Mathf.Clamp01(s.ExpPercent / 100f);
            _expText.text = Percent(s.ExpPercent);
            _broken.gameObject.SetActive(s.BrokenEquip);

            if (c != null && CharacterSheets.Load() != null)
            {
                if (_rig == null)
                {
                    _rig = new CharacterRig(_portrait, CharacterSheets.Load(), Spec.PortraitZoom * HudStageSpec.Scale);
                    _rig.Root.anchoredPosition = Spec.PortraitFoot * HudStageSpec.Scale;
                    _rig.FacingRight = true;
                }
                _rig.Show(c, options ?? CharacterOptionSet.Default());
                _fallback.gameObject.SetActive(false);
            }
            else _fallback.gameObject.SetActive(true);
        }

        public static string Percent(float p) => (Mathf.Floor(p * 10) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";
    }
}
