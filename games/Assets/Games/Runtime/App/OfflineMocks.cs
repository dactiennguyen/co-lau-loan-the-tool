using System;
using Games.Core.AutoFarm;
using Games.Core.Common;
using Games.Core.Craft;
using Games.Core.Clan;
using Games.Core.Smith;
using Games.UI.Screens;

namespace Games
{
    /// <summary>
    /// Nguồn giả của chế độ Offline, do Games.Dev (chỉ có trong Editor và bản <c>CLLT_MOCK</c>) đăng ký lúc khởi động. Bản build
    /// không có Games.Dev: mọi ô null, Offline không có các phần đó. Màn và HUD đọc qua <see cref="Services.Offline"/>, không đọc
    /// <see cref="Registered"/>.
    /// </summary>
    public sealed class OfflineMocks
    {
        /// <summary>
        /// Chỗ Games.Dev đăng ký (<c>RuntimeInitializeOnLoadMethod</c> BeforeSceneLoad, trước khi <see cref="GameApp"/> dựng
        /// <see cref="Services"/>). Runtime không tham chiếu được Games.Dev nên cần một chỗ chung cho cả tiến trình; chỉ
        /// <see cref="GameApp"/> đọc nó.
        /// </summary>
        public static OfflineMocks Registered { get; } = new OfflineMocks();

        /// <summary>Dữ liệu HUD giả (túi, nhân vật, nhiệm vụ…); Online thì là nguồn dự phòng của <see cref="RemoteWorldSource"/>.</summary>
        public IWorldDataSource World;

        /// <summary>Trận giả.</summary>
        public IBattleSource Battle;

        /// <summary>Cửa hàng NPC giả; null thì Offline không mở cửa hàng.</summary>
        public IShopSource Shop;

        /// <summary>Pháp sư giả, tính trên túi của HUD.</summary>
        public Func<HudState, ISmithService> Smith;

        /// <summary>Chế tạo giả, tính trên túi của HUD và cấp, giới tính của nhân vật.</summary>
        public Func<HudState, Func<CharacterRecord>, ICraftService> Craft;

        /// <summary>Qua cổng, rơi đồ sau trận, nhặt, chat của người giả trên bản đồ.</summary>
        public IMapEventSource MapEvents;

        /// <summary>Trả lời gói Auto ngay trên máy; tham số hai là cấp nhân vật.</summary>
        public Func<byte[], int, AutoStatus> Auto;

        /// <summary>Hương Lão: (HUD, cấp nhân vật, chữ của nút) → việc phải làm; null là nút không phải của mock.</summary>
        public Func<HudState, int, string, ElderReply> Elder;

        /// <summary>Lật hình may mắn ngay trên máy; null: báo chưa nối máy chủ.</summary>
        public WorldHud.OfflineLuckyFlip Lucky;

        /// <summary>Thưởng mốc giả của Lật hình: mở cửa sổ thì đặt đợt giả vào <see cref="HudState.Lucky"/>; null: không có đợt.</summary>
        public Action<HudState> LuckyEvent;

        /// <summary>Sứ quân giả (server giả trả lời bằng gói thật); null: báo chưa nối máy chủ.</summary>
        public Func<IClanService> Clan;
    }
}
