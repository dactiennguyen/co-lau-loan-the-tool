using System.Collections.Generic;
using Games.Core.Text;

namespace Games.Core.Battle.Net
{
    /// <summary>Trận chế độ Online (Core/Battle/Net/RemoteBattleSession.cs).</summary>
    public static class RemoteBattleSpec
    {
        /// <summary>Nộ đầy: <c>rage_full</c> trong <c>[battle]</c> của game-server/data/world.toml (server không gửi trong gói).</summary>
        public const int RageFull = 100;

        /// <summary>Cấp kỹ năng của quái: <c>mob_skill_level</c> trong <c>[battle]</c> của world.toml (server không gửi).</summary>
        public const int MobSkillLevel = 1;

        /// <summary>Bình dùng được trong trận, mã server (world.toml: <c>use = { hp… }</c> / <c>use = { mp… }</c>): 0 Hoàn Linh Dược,
        /// 1 Bình máu nhỏ (đồ mẫu); 10001 Kim Đan Dược, 2 Bình nội lực nhỏ (đồ mẫu).</summary>
        public static readonly IReadOnlyList<uint> HpPotions = new uint[] { 0, 1 }, MpPotions = new uint[] { 10001, 2 };

        /// <summary>
        /// Server cũ (giao thức dưới <c>Opcodes.RefusedProtocol</c>) từ chối một nước chỉ bằng Notice, nhưng Notice cũng tới vì việc khác
        /// (thư thưởng boss, báo toàn server). Notice tới lúc đang chờ kết quả nước đi chỉ tính là từ chối nếu sau số tick này (25
        /// tick/giây: khoảng 1,8 s) kết quả vẫn chưa về. Server trả kết quả ngay trong lúc xử lý gói, nên kết quả thật về trước hạn này
        /// trừ khi mạng rất chậm. Xoá khi không còn chơi với server cũ.
        /// </summary>
        public const int RejectWaitTicks = 45;

        /// <summary>
        /// Bản làm lại (12/12): nước đã gửi mà quá số tick này (khoảng 15 s ở 25 tick/giây) không có kết quả, không Notice, không
        /// BattleSkip thì coi như bị từ chối (như <see cref="RejectWaitTicks"/>), để màn trận không chờ mãi khi gói trả lời mất. Kết quả
        /// về muộn hơn vẫn nhận ra nhờ seq (docs/app/battle-screen.md#số-thứ-tự-gói-trận). Cũng là hạn an toàn của lời thách đấu khi
        /// server báo từ chối bằng Refused (<c>PendingRequests</c>): quá hạn mà không có BattleStart hay Refused thì đóng hộp VS.
        /// </summary>
        public const int AnswerWaitTicks = 375;

        /// <summary>Lời của <c>RemoteBattleSession.Rejected</c> khi lời thách đấu quá <see cref="AnswerWaitTicks"/> mà server không trả lời.</summary>
        public static string NoAnswer => L.T("common.error.timeout");

        /// <summary>Xem trận: còn chừng này lượt chưa diễn thì tua nhanh (<see cref="RemoteBattleSession.Behind"/>). Hai người tự đánh đi nhanh hơn
        /// hoạt cảnh thì bình thường cũng có một hai lượt chờ.</summary>
        public const int WatchBehindTurns = 4;
    }
}
