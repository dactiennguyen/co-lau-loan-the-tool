using Games.Core.Match3;

namespace Games.Core.Battle.Rules
{
    /// <summary>Màn trận mà <see cref="BattleFlow"/> điều khiển: hoạt cảnh, âm thanh, gửi nước.</summary>
    public interface IBattleStage
    {
        void FillBoard(Board board);
        void ClearBoard(Board board);
        void SwapPieces(Move move);
        void SwapBack(Move move);
        void ClearWave(Wave wave, int index, int side);
        void DropWave(Wave wave);
        void ShowTurn(int side, bool changed);
        void ShowCount(int side, int count);
        void ClockStarted(int startTick, int turnMs);
        void ClockStopped();
        void ShowHint(Move move);
        void HideHint();
        /// <summary>Áp máu, nội lực, nộ của kết quả. Đòn theo giờ (<see cref="MoveResult.Blow"/>) chỉ áp số, diễn ở <see cref="ShowBlow"/>.</summary>
        void ApplyUnits(MoveResult result);
        /// <summary>Diễn một đòn theo giờ đã áp: quái lao lên chém 3 kiếm, mình trúng đòn, số sát thương, thanh máu hai bên.</summary>
        void ShowBlow(MoveResult blow);
        bool FightersSettled { get; }
        /// <summary>Lưới an toàn (bản làm lại): đưa hai người về chỗ đứng, đứng yên (<see cref="BattleFlowSpec.End.SettleTicks"/>).</summary>
        void SettleFighters();
        void TakeEnd(bool won);
        void ShowEnd(bool won);
        void ShowNoMoves();
        void Leave();
        void MobGlide(Move move);
        void MobCursor(Move move);
        /// <summary>Nước tự chơi sắp đi: con trỏ bên mình lướt tới ô nguồn (<see cref="BattleFlowSpec.Auto.CursorPause"/>).</summary>
        void AutoGlide(Move move);
        void Waiting(bool on);
        void Sound(string key);
        /// <summary>Gửi nước cho server; false khi không gửi được (<see cref="BattleFlow"/> đổi lại / trả lượt thay vì chờ mãi).</summary>
        bool SendSwap(Move move);
        bool SendSkill(int skill);
        bool SendItem(int slot);
        int CastSkill(MoveResult result);
        void RequestMobMove();
    }
}
