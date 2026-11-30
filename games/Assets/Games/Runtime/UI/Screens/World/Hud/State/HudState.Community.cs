using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class SocialLink
        {
            public int type;
            public string name = "", url = "";
        }

        public List<SocialLink> socialLinks = new List<SocialLink>
        {
            new SocialLink { type = 1, url = "https://www.facebook.com/colauloanthe" },
            new SocialLink { type = 2, url = "https://www.facebook.com/groups/colauloanthe" },
            new SocialLink { type = 3, url = "https://colauloanthe.vn/zalo/go" },
        };
    }
}
