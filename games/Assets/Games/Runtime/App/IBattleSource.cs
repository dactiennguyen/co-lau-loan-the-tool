using System;
using Games.Core.Battle.Rules;
using Games.Core.Common;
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
        /// <summary>Server bỏ lượt của mình (chế độ Online, BattleSkip): thôi nhận nước ngay.</summary>
        event Action TurnLost;
        /// <summary>Câu chat của người khác trong trận (khiêu chiến): chữ, bên theo phía mình (0 dưới, 1 trên). Người đã chặn chat thì
        /// không báo. Bên −1: câu của mình bị server từ chối, chữ là lời từ chối.</summary>
        event Action<string, int> Heard;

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
