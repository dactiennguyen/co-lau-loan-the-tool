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

        /// <summary>
        /// Link của game (cùng link với trang web, web/src/lib/game.ts): Zalo đứng đầu vì là kênh ưu tiên, rồi trang Facebook.
        /// Game gốc có thêm ô Nhóm Facebook (loại 2); game này chưa có nhóm nên không hiện ô đó.
        /// </summary>
        public List<SocialLink> SocialLinks = new List<SocialLink>
        {
            new SocialLink { Type = 3, Url = "https://zalo.me/g/lzubzmrzspznvoc38tix" },
            new SocialLink { Type = 1, Url = "https://www.facebook.com/profile.php?id=61597261376428" },
        };
    }
}
