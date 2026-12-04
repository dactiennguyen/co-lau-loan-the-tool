using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI
{
    public static class TextMeasure
    {
        public static string Shorten(string text, Font font, float stageSize, int stageWidth)
        {
            if (font == null || string.IsNullOrEmpty(text)) return text ?? "";
            int px = Mathf.RoundToInt(stageSize * HudStageSpec.Scale);
            font.RequestCharactersInTexture(text, px);
            int Char(char c) => font.GetCharacterInfo(c, out CharacterInfo info, px) ? info.advance : 0;
            int Text(string s)
            {
                int w = 0;
                foreach (char c in s) w += Char(c);
                return w;
            }
            return GameText.Shorten(text, Text, Char, Mathf.RoundToInt(stageWidth * HudStageSpec.Scale));
        }
    }
}
