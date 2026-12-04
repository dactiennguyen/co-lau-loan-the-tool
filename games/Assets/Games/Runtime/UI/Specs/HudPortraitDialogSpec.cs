using UnityEngine;

namespace Games.UI.Specs
{
    // docs/remake/portrait-mode.md#cửa-sổ: khung Dialog của game gốc khi dọc (Frida P-friends/P-quests/P-shop.tw.log 03/12, stage 500×1068).
    // Dialog lấp stage, hàng buttonTable rỗng 6 ở đáy, bảng khung đặt giữa phần còn lại (Table làm tròn chiều cao bảng, sàn y lên).
    // Khung rộng hơn stage (Nhiệm vụ 528) thì cả Dialog thu stage/rộng quanh gốc (0, 0): gốc Dialog 528 × 1127,8, khung thấy ở (0, 301,9).
    public static class HudPortraitDialogSpec
    {
        public const float BottomRow = 6;
        /// <summary>NinePatch <c>panel_dialog_white</c> 20/20/44/20: bảng nội dung lùi chừng đó trong khung.</summary>
        public const float PadX = 20, PadTop = 44, PadBottom = 20;

        public static float Scale(float w, float stageW) => Mathf.Min(1, stageW / w);

        /// <summary>Khung trên stage dọc thật: (x, đỉnh y xuống) đã thu, rộng × cao chưa thu (thu <see cref="Scale"/> quanh góc trên-trái).</summary>
        public static Rect Box(float w, float h, float stageW, float stageH)
        {
            float s = Scale(w, stageW);
            float rootW = stageW / s, rootH = stageH / s;
            float inner = Mathf.Round(rootH - BottomRow);
            float x = Mathf.Floor((rootW - w) / 2);
            float yUp = Mathf.Floor((inner - h) / 2);
            float top = rootH - BottomRow - yUp - h;
            return new Rect(x * s, top * s, w, h);
        }
    }
}
