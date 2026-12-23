using System;
using System.Collections.Generic;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Match3;
using Games.Core.Skills;
using UnityEngine;

namespace Games.Dev
{
    public sealed class OfflineBattleSource : IBattleSource
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => OfflineMocks.Registered.Battle = new OfflineBattleSource();

        public event Action<BattleStart> Started;
        public event Action<bool> Turn;
        public event Action<MoveResult> Moved;
        // Bản Offline không từ chối nước nào (nước sai đã bị chặn ở client).
        public event Action<string> Rejected { add { } remove { } }
        public event Action TurnLost { add { } remove { } }
        public event Action<string, int> Heard { add { } remove { } }

        readonly List<(int at, Action run)> _due = new List<(int, Action)>();
        OfflineBattle _battle;
        int _now, _turnAt;
        bool _live;

        public OfflineBattle Battle => _battle;
        public int Seed = Environment.TickCount;

        public void Challenge(BattleTarget target, CharacterRecord player)
        {
            _due.Clear();
            _live = false;
            _battle = new OfflineBattle(new System.Random(Seed));
            int element = player != null && BattleSkillSpec.Elements.IndexOf((Element)player.element) >= 0 ? player.element : (int)BattleSkillSpec.Elements[0];
            List<Games.Core.Skills.OwnedSkill> learned = MockSkills.Current.Count > 0 && MockSkills.Current[0].Id / BattleSkillSpec.Stride == element ? MockSkills.Current : null;
            BattleStart start = _battle.Open(player?.name ?? "", player?.level ?? 1, target, element, learned);
            Later(OfflineBattleSpec.StartTicks, () => Started?.Invoke(Copy(start)));
        }

        static BattleStart Copy(BattleStart s)
        {
            var c = new BattleStart
            {
                Uuid = s.Uuid, Player = s.Player.Clone(), Opponent = s.Opponent.Clone(), Board = (short[])s.Board.Clone(), TurnSeconds = s.TurnSeconds,
                PlayerFirst = s.PlayerFirst, AutoFight = s.AutoFight, Kind = s.Kind,
            };
            foreach (BattleItem it in s.Items) c.Items.Add(new BattleItem { Slot = it.Slot, ItemId = it.ItemId, Quantity = it.Quantity, Potion = it.Potion });
            return c;
        }

        public void Join()
        {
            if (_battle == null) return;
            _live = true;
            GiveTurn(1);
        }

        public bool Swap(Move move)
        {
            MoveResult r = _battle?.PlayerMove(move);
            if (r == null) return false;
            Later(1, () => Moved?.Invoke(r));
            if (!r.End) GiveTurn(OfflineBattleSpec.TurnTicks);
            return true;
        }

        public bool UseSkill(int skill)
        {
            MoveResult r = _battle?.PlayerSkill(skill);
            if (r == null) return false;
            Later(1, () => Moved?.Invoke(r));
            if (!r.End) GiveTurn(OfflineBattleSpec.TurnTicks);
            return true;
        }

        public bool UseItem(int slot)
        {
            MoveResult r = _battle?.PlayerItem(slot);
            if (r == null) return false;
            Later(1, () => Moved?.Invoke(r));
            if (!r.End) GiveTurn(OfflineBattleSpec.TurnTicks);
            return true;
        }

        public void Say(string text) => Said = text;

        public string Said { get; private set; }

        public void RequestMobMove()
        {
            MoveResult r = _battle?.MobMove();
            if (r == null) return;
            Later(1, () => Moved?.Invoke(r));
            if (!r.End) GiveTurn(OfflineBattleSpec.TurnTicks);
        }

        public void StopAuto(int first, int second) => AutoStop = (first, second);

        public (int first, int second)? AutoStop { get; private set; }

        public void Surrender()
        {
            _due.Clear();
            _live = false;
            _battle = null;
        }

        /// <summary>Trận giả chạy trong cùng app nên không bao giờ dồn lượt.</summary>
        public bool Behind => false;

        public void Tick()
        {
            _now++;
            for (int i = 0; i < _due.Count; i++)
            {
                if (_due[i].at > _now) continue;
                Action run = _due[i].run;
                _due.RemoveAt(i--);
                run();
            }
            if (_live && _battle != null && !_battle.Over && _battle.Side == 0 &&
                (_now - _turnAt) * BattleFlowSpec.TickMs >= OfflineBattleSpec.TimeoutMs)
            {
                _battle.PassTurn();
                GiveTurn(0);
            }
        }

        void GiveTurn(int delay)
        {
            Later(delay, () =>
            {
                if (_battle == null || _battle.Over) return;
                _turnAt = _now;
                Turn?.Invoke(_battle.Side == 0);
            });
        }

        void Later(int ticks, Action run) => _due.Add((_now + ticks, run));
    }
}
