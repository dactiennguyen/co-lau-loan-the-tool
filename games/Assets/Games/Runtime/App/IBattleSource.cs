using System;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Match3;

namespace Games
{
    public interface IBattleSource
    {
        event Action<BattleStart> Started;
        event Action<bool> Turn;
        event Action<MoveResult> Moved;
        /// <summary>Lời thách đấu hay nước vừa gửi bị từ chối (chế độ Online: server chỉ gửi Notice); kèm lời báo.</summary>
        event Action<string> Rejected;

        void Challenge(BattleTarget target, CharacterRecord player);
        void Join();
        void Swap(Move move);
        void UseSkill(int skill);
        void UseItem(int slot);
        void Say(string text);
        void RequestMobMove();
        void Surrender();
        void StopAuto(int first, int second);
        void Tick();
    }
}
