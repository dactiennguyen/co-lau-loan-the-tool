namespace Games.Core.Battle.Net
{
    /// <summary>Trận chế độ Online (Core/Battle/Net/RemoteBattle.cs).</summary>
    public static class RemoteBattleSpec
    {
        /// <summary>Nộ đầy: <c>rage_full</c> trong <c>[battle]</c> của game-server/data/world.toml (server không gửi trong gói).</summary>
        public const int RageFull = 100;

        /// <summary>Kiểu trận tính giờ của BattleStart (Bạch Hổ, Luyện Ngục; game-server/docs/rules/battle.md#trận-tính-giờ): lượt luôn là của
        /// mình, quái đánh theo đồng hồ (BattleBlow).</summary>
        public const int TimedKind = 1;

        /// <summary>Cấp kỹ năng của quái: <c>mob_skill_level</c> trong <c>[battle]</c> của world.toml (server không gửi).</summary>
        public const int MobSkillLevel = 1;

        /// <summary>Thanh thứ ba của hộp kết quả (thể lực, như <c>HudState.Stamina</c>): server chưa có, giữ đầy.</summary>
        public const long Stamina = 10000;

        /// <summary>Bình dùng được trong trận, mã server (world.toml: <c>use = { hp… }</c> / <c>use = { mp… }</c>): 0 Hoàn Linh Dược,
        /// 1 Bình máu nhỏ (đồ mẫu); 10001 Kim Đan Dược, 2 Bình nội lực nhỏ (đồ mẫu).</summary>
        public static readonly uint[] HpPotions = { 0, 1 }, MpPotions = { 10001, 2 };

        /// <summary>
        /// Server từ chối một nước chỉ bằng Notice, nhưng Notice cũng tới vì việc khác (thư thưởng boss, báo toàn server). Notice tới lúc
        /// đang chờ kết quả nước đi chỉ tính là từ chối nếu sau số tick này (tick = khung hình, 60 khung/giây: khoảng 0,75 s) kết quả
        /// vẫn chưa về. Server trả kết quả ngay trong lúc xử lý gói, nên kết quả thật về trước hạn này trừ khi mạng rất chậm.
        /// </summary>
        public const int RejectWaitTicks = 45;
    }
}
