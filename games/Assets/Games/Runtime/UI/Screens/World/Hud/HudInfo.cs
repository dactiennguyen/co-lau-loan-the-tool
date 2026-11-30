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
        readonly Image hpFill, lagFill, expFill, broken;
        readonly Text hpText, expText, nameText, levelText;
        readonly RectTransform portrait;
        CharacterRig rig;
        readonly Image fallback;

        public HudInfo(RectTransform parent, Action open)
        {
            RectTransform root = Hu.Node(parent, "Info", Spec.Root);
            Hu.Img(root, "Panel", Spec.Panel, Spec.PanelRect);
            Hu.Img(root, "HpTrough", Spec.Trough, Spec.HpTrough);
            lagFill = Bar(root, "HpLag", Spec.HpLag, Spec.HpBar);
            hpFill = Bar(root, "Hp", Spec.HpFill, Spec.HpBar);
            Hu.Nine(root, "ExpTrough", Spec.Trough, Spec.ExpTroughSlice, Spec.ExpTrough);
            expFill = Bar(root, "Exp", Spec.ExpFill, Spec.ExpBar);
            hpText = Hu.Txt(root, "HpText", "", Spec.BarTextSize, Color.white, true, TextAnchor.MiddleCenter, Spec.HpText, Edge.TL, Spec.BarTextOutline, Color.black);
            expText = Hu.Txt(root, "ExpText", "", Spec.BarTextSize, Color.white, true, TextAnchor.MiddleCenter, Spec.ExpText, Edge.TL, Spec.BarTextOutline, Color.black);
            Hu.Img(root, "PortraitBg", Spec.PortraitBg, Spec.PortraitBgRect);
            Image mask = UiKit.Image("Portrait", root, Color.white, UiKit.Circle);
            Hu.Put(mask.rectTransform, Spec.PortraitMask);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            mask.raycastTarget = false;
            portrait = mask.rectTransform;
            fallback = Hu.Img(portrait, "Fallback", Spec.Fallback, Spec.FallbackRect);
            Hu.Img(root, "Ring", Spec.Ring, Spec.RingRect);
            Hu.Img(root, "LevelBadge", Spec.LevelBadge, Spec.LevelBadgeRect);
            levelText = Hu.Txt(root, "Level", "", Spec.LevelSize, Color.white, true, TextAnchor.MiddleCenter, Spec.LevelText, Edge.TL, HudFontSpec.Outline, Color.black);
            if (Hu.Art != null && Hu.Art.title != null) levelText.font = Hu.Art.title;
            nameText = Hu.Txt(root, "Name", "", Spec.NameSize, Color.white, true, TextAnchor.MiddleLeft, Spec.NameText, Edge.TL, HudFontSpec.Outline, Color.black);
            broken = Hu.Img(root, "Broken", Spec.Broken, Spec.BrokenRect);
            broken.gameObject.SetActive(false);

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
            nameText.text = c != null ? c.name : "";
            levelText.text = c != null ? c.level.ToString() : "";
            float hp = s.maxHp > 0 ? Mathf.Clamp01((float)s.hp / s.maxHp) : 0;
            hpFill.fillAmount = hp;
            lagFill.fillAmount = hp;
            hpText.text = $"{s.hp}/{s.maxHp}";
            expFill.fillAmount = Mathf.Clamp01(s.expPercent / 100f);
            expText.text = Percent(s.expPercent);
            broken.gameObject.SetActive(s.brokenEquip);

            if (c != null && CharacterSheets.Load() != null)
            {
                if (rig == null)
                {
                    rig = new CharacterRig(portrait, CharacterSheets.Load(), Spec.PortraitZoom * HudStageSpec.Scale);
                    rig.Root.anchoredPosition = Spec.PortraitFoot * HudStageSpec.Scale;
                    rig.FacingRight = true;
                }
                rig.Show(c, options ?? CharacterOptionSet.Default());
                fallback.gameObject.SetActive(false);
            }
            else fallback.gameObject.SetActive(true);
        }

        public static string Percent(float p) => (Mathf.Floor(p * 10) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";
    }
}
