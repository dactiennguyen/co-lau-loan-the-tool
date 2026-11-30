using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class SocialLink
        {
            public int Type;
            public string Name = "", Url = "";
        }

        public List<SocialLink> SocialLinks = new List<SocialLink>
        {
            new SocialLink { Type = 1, Url = "https://www.facebook.com/colauloanthe" },
            new SocialLink { Type = 2, Url = "https://www.facebook.com/groups/colauloanthe" },
            new SocialLink { Type = 3, Url = "https://colauloanthe.vn/zalo/go" },
        };
    }
}
