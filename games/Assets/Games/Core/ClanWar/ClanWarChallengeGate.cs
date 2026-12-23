namespace Games.Core.ClanWar
{
    /// <summary>
    /// Khiêu chiến ở Tàn Sát gửi DuelInvite và vào trận ngay khi DuelStart tới: chặn bấm lại tới khi có kết quả (DuelStart, Notice từ
    /// chối) hay hết <see cref="ClanWarSpec.ChallengeWaitMs"/>, để bấm đúp không gửi hai lời mời.
    /// </summary>
    public sealed class ClanWarChallengeGate
    {
        long _until = long.MinValue;

        /// <summary>Đang chờ kết quả lần bấm trước lúc <paramref name="nowMs"/>.</summary>
        public bool Waiting(long nowMs) => nowMs < _until;

        /// <summary>Bắt đầu một lần khiêu chiến; false khi lần trước còn chờ (bỏ lần bấm này).</summary>
        public bool TryStart(long nowMs)
        {
            if (Waiting(nowMs)) return false;
            _until = nowMs + ClanWarSpec.ChallengeWaitMs;
            return true;
        }

        /// <summary>Có kết quả (vào trận, bị từ chối, gửi không được): bấm lại được ngay.</summary>
        public void Settle() => _until = long.MinValue;
    }
}
