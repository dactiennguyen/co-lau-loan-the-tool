using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Ảnh và chữ của hộp thoại NPC: cùng bộ khung với các cửa sổ của game (<see cref="HudFrameSpec"/>); kích thước ở
    /// <see cref="Games.Core.Map.NpcDialogSpec"/>, icon từng nút ở <c>ServerTextSpec.NpcMenu</c>.
    /// </summary>
    public static class NpcDialogViewSpec
    {
        /// <summary>Quay lại menu cha, cạnh nút đóng.</summary>
        public const string Back = "ui/x1/icon_prev";
        /// <summary>Thẻ trống của icon túi: đặt icon không có thẻ lên để mọi ô nhìn như ô đồ trong Hành trang.</summary>
        public const string Card = "ui/npc_card";
        public const string TextUp = "ui/x1/btn_blue", TextDown = "ui/x1/btn_blue_pressed";

        public const float TextSize = 15, CaptionSize = 13, ButtonText = 15;
        public static readonly Color TextColor = Color.black;

        /// <summary>Bảng tên: tên NPC, hay tên nhóm ở menu con; chữ dài thì bảng rộng theo.</summary>
        public const float PlateTop = 2, PlatePad = 30;

        /// <summary>Icon trên thẻ trống: phần cạnh thẻ nó chiếm; ảnh ghép <see cref="Composed"/> đã chừa mép sẵn.</summary>
        public const float IconShare = 0.8f, ComposedShare = 0.94f;
        public const string Composed = "ui/npc_";

        /// <summary>Lề hai bên của nút chữ khi đo bề rộng.</summary>
        public const float TextPad = 14;
    }
}
