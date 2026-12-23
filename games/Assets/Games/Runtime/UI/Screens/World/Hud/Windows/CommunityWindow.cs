using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommunitySpec = Games.UI.Specs.HudCommunitySpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class CommunityWindow : HudWindowBase
    {
        public CommunityWindow(HudWindows host) : base(host) { }

        public void Open()
        {
            HudState s = Hud.State;
            const int cols = CommunitySpec.Columns;
            int rows = Mathf.Max(1, (s.SocialLinks.Count + cols - 1) / cols);
            float h = CommunitySpec.BaseH + (rows - 1) * CommunitySpec.RowStep;
            RectTransform f = Dialog("Community", L.T("community.title"), CommunitySpec.BoxX, (HudStageSpec.Height - h) / 2 - CommunitySpec.BoxRaise,
                CommunitySpec.BoxW, h);
            for (int i = 0; i < s.SocialLinks.Count; i++)
            {
                HudState.SocialLink link = s.SocialLinks[i];
                float cx = CommunitySpec.FirstCenterX + CommunitySpec.CellW * (i % cols), y = CommunitySpec.FirstY + CommunitySpec.RowStep * (i / cols);
                Image hit = UiKit.Hit(f, "Link " + i, cx - CommunitySpec.CellW / 2, y, CommunitySpec.CellW, CommunitySpec.CellH);
                (string label, string icon) = SocialStyle(link.Type);
                UiKit.Img(hit.transform, "Icon", icon, CommunitySpec.Icon);
                UiKit.Txt(hit.transform, "Label", string.IsNullOrEmpty(link.Name) ? label : link.Name, TextStyle.Heading(CommunitySpec.LabelSize, Ink, TextAnchor.MiddleCenter), CommunitySpec.Label);
                string url = link.Url;
                UiKit.Click(hit, () => { if (!string.IsNullOrEmpty(url)) Application.OpenURL(url); }).transition = Selectable.Transition.None;
            }
        }

        static (string, string) SocialStyle(int type) => type switch
        {
            CommunitySpec.TypeFanpage => ("Fanpage", CommunitySpec.FanpageIcon),
            CommunitySpec.TypeGroup => (L.T("community.type.group"), CommunitySpec.GroupIcon),
            CommunitySpec.TypeZalo => ("Zalo", CommunitySpec.ZaloIcon),
            _ => (L.T("community.type.other"), CommunitySpec.OtherIcon),
        };
    }
}
