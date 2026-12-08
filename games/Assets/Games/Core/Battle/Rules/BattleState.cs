namespace Games.Core.Battle.Rules
{
    /// <summary>
    /// Trạng thái của <see cref="BattleFlow"/>. Số là số trạng thái của game gốc (<c>sqnc.d(n)</c>), giữ nguyên để đối chiếu
    /// binary và comment (ví dụ "a48 → d(9)"); <see cref="Gone"/> là của bản làm lại: trận đã rời màn.
    /// </summary>
    // docs/app/battle-screen.md
    public enum BattleState
    {
        Gone = -1,
        Fill = 0,
        Swap = 1,
        SwapBack = 2,
        Clear = 3,
        Drop = 4,
        Scan = 5,
        Turn = 7,
        Input = 8,
        End = 9,
        NewBoard = 10,
        Skill = 11,
        Idle = 15,
        Leave = 16,
        /// <summary>Vừa áp kết quả dùng bình (<c>sqnc.b(III)</c> gọi <c>d(19)</c>): chờ rồi về <see cref="Idle"/>.</summary>
        Item = 19,
        NoMove = 20,
    }
}
