using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Match3;

namespace Games.Tests
{
    /// <summary>
    /// Sân khấu trận giả cho test <see cref="BattleFlow"/>: mọi hàm không làm gì, võ sĩ luôn đứng yên
    /// (<see cref="FightersSettled"/>), tung kỹ năng trả 0 tick. Test cần ghi lại hay chuyển tiếp hàm nào thì kế thừa và
    /// <c>override</c> đúng hàm đó.
    /// </summary>
    internal class FakeStage : IBattleStage
    {
        public virtual void FillBoard(Board board) { }
        public virtual void ClearBoard(Board board) { }
        public virtual void SwapPieces(Move move) { }
        public virtual void SwapBack(Move move) { }
        public virtual void ClearWave(Wave wave, int index, int side) { }
        public virtual void DropWave(Wave wave) { }
        public virtual void ShowTurn(int side, bool changed) { }
        public virtual void ShowCount(int side, int count) { }
        public virtual void ClockStarted(int startTick, int turnMs) { }
        public virtual void ClockStopped() { }
        public virtual void ShowHint(Move move) { }
        public virtual void HideHint() { }
        public virtual void ApplyUnits(MoveResult result) { }
        public virtual void ShowBlow(MoveResult blow) { }
        public virtual bool FightersSettled => true;
        public virtual void SettleFighters() { }
        public virtual void TakeEnd(bool won) { }
        public virtual void ShowEnd(bool won) { }
        public virtual void ShowNoMoves() { }
        public virtual void Leave() { }
        public virtual void MobGlide(Move move) { }
        public virtual void MobCursor(Move move) { }
        public virtual void AutoGlide(Move move) { }
        public virtual void Waiting(bool on) { }
        public virtual void Sound(string key) { }
        public virtual bool SendSwap(Move move) => true;
        public virtual bool SendSkill(int skill) => true;
        public virtual bool SendItem(int slot) => true;
        public virtual int CastSkill(MoveResult result) => 0;
        public virtual void RequestMobMove() { }
    }

    /// <summary>Sân khấu giả của trận Online: lượt đi, kỹ năng, bình và yêu cầu nước đi của quái gửi thẳng qua
    /// <see cref="RemoteBattleSession"/>.</summary>
    internal class RemoteFakeStage : FakeStage
    {
        protected readonly RemoteBattleSession Battle;

        public RemoteFakeStage(RemoteBattleSession battle) => Battle = battle;

        public override bool SendSwap(Move move) => Battle.Swap(move);
        public override bool SendSkill(int skill) => Battle.UseSkill(skill);
        public override bool SendItem(int slot) => Battle.UseItem(slot);
        public override void RequestMobMove() => Battle.RequestMobMove();
    }
}
