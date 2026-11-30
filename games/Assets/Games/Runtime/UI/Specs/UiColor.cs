using UnityEngine;

namespace Games.UI.Specs
{
    public static class UiColor
    {
        public static Color Of(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        public static Color Of(uint rgb, float alpha)
        {
            Color c = Of(rgb);
            c.a = alpha;
            return c;
        }
    }
}
