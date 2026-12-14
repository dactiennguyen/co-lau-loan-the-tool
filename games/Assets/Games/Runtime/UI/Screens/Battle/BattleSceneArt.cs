using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>Nền trận của một nhóm bản đồ (<see cref="BattleSceneSpec"/>): ảnh màn ngang 2148×1200 và ảnh màn dọc 1024×1024.</summary>
    public sealed class BattleSceneArt : ScriptableObject
    {
        public Sprite wide, tall;

        public Sprite For(bool portrait) => portrait ? tall : wide;

        /// <summary>Nạp trước cảnh của bản đồ vừa mở, bỏ cảnh của bản đồ cũ khỏi bộ nhớ.</summary>
        public static void Prepare(int map) => GameContent.Prepare(BattleSceneSpec.ForMap(map));

        /// <summary>Cảnh của bản đồ; null khi bản đồ không có cảnh riêng hay nạp lỗi (dùng nền chung).</summary>
        public static BattleSceneArt ForMap(int map) => GameContent.Prepared<BattleSceneArt>(BattleSceneSpec.ForMap(map));
    }
}
