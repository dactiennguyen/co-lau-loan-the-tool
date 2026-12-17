using System.Collections.Generic;
using Games.Core.Art;
using UnityEngine;
using FxSpec = Games.UI.Specs.HudItemInfoSpec.Fx;

namespace Games.UI.Screens
{
    /// <summary>
    /// Khung hình viền ô +17…+20 (<c>design/slot-fx/bake.py</c>). Tấm nằm trong bản cài (Resources) để không phải đổi đời dữ liệu tải sau;
    /// mỗi cấp chỉ nạp khi có ô dùng tới.
    /// </summary>
    static class SlotBlazeArt
    {
        static readonly Dictionary<int, Sprite[]> Cache = new Dictionary<int, Sprite[]>();

        /// <summary><see cref="SlotFxSpec.Steps"/> khung của cấp; null khi cấp không có viền riêng hay thiếu tấm.</summary>
        public static Sprite[] Frames(int plus)
        {
            int level = SlotFx.Blaze(plus);
            if (level == 0) return null;
            if (Cache.TryGetValue(level, out Sprite[] frames) && frames[0] != null) return frames;
            var sheet = Resources.Load<Texture2D>(FxSpec.Blaze + level);
            if (sheet == null) return null;
            float w = (float)sheet.width / SlotFxSpec.BlazeColumns, h = (float)sheet.height / SlotFxSpec.BlazeRows;
            frames = new Sprite[SlotFxSpec.Steps];
            for (int i = 0; i < frames.Length; i++)
            {
                int column = i % SlotFxSpec.BlazeColumns, row = i / SlotFxSpec.BlazeColumns;
                frames[i] = Sprite.Create(sheet, new Rect(column * w, sheet.height - (row + 1) * h, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
                frames[i].name = sheet.name + "#" + i;
            }
            return Cache[level] = frames;
        }
    }
}
