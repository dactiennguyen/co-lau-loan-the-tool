namespace Games.Core.AutoFarm
{
    /// <summary>
    /// Trạng thái tự động ngoài bản đồ (<c>com.mh.a.sqb.C</c>): 0 tắt, 1 chờ server, 2 tìm quái và đi, 4 đã chém (chờ vào trận),
    /// 5 trong trận, 6 sau trận (nhặt, sửa), 8 tạm dừng. Số giữ đúng của binary; tên từng trạng thái chạy là của bản làm lại, ba
    /// nhóm a/b/d là của binary.
    /// </summary>
    // docs/app/auto-fight-original.md#trạng-thái-commhasqbc
    public enum AutoFarmPhase
    {
        Off = 0,
        Waiting = 1,
        Seeking = 2,
        Challenging = 4,
        Battle = 5,
        AfterBattle = 6,
        Paused = 8,
        BattleAlt = 9,
    }
}
