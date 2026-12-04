using System;
using System.Collections.Generic;
using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Match3;

namespace Games
{
    /// <summary>
    /// Trận theo server (chế độ Online, bước 4 của docs/remake/client-server-plan.md): <see cref="RemoteBattle"/> đổi gói server thành
    /// sự kiện trận; lớp này điền những gì server không gửi trong BattleStart: tên, cấp, hệ, kỹ năng đã học của người chơi (CharacterInfo,
    /// Skills), túi bình dùng được trong trận (Bag), hình và IQ của quái (từ con quái trên bản đồ).
    /// </summary>
    public sealed class RemoteBattleSource : IBattleSource
    {
        readonly RemoteBattle _battle;
        readonly RemoteCharacter _character;
        BattleTarget _target;
        CharacterRecord _player;

        public RemoteBattleSource(RemoteBattle battle, RemoteCharacter character)
        {
            _battle = battle ?? throw new ArgumentNullException(nameof(battle));
            _character = character;
            _battle.Started += OnStarted;
            _battle.Turn += mine => Turn?.Invoke(mine);
            _battle.Moved += r => Moved?.Invoke(r);
            _battle.Rejected += text => Rejected?.Invoke(text);
            _battle.TurnLost += () => TurnLost?.Invoke();
        }

        public event Action<BattleStart> Started;
        public event Action<bool> Turn;
        public event Action<MoveResult> Moved;
        public event Action<string> Rejected;
        public event Action TurnLost;

        public RemoteBattle Battle => _battle;

        public void Challenge(BattleTarget target, CharacterRecord player)
        {
            _target = target;
            _player = player;
            if (target == null || !_battle.Challenge(target.Spawn)) Rejected?.Invoke(null);
        }

        public void Join() => _battle.Join();

        public void Swap(Move move) => _battle.Swap(move);

        public void UseSkill(int skill) => _battle.UseSkill(skill);

        /// <summary><paramref name="slot"/>: <see cref="BattleItem.Slot"/> = ô túi bên server.</summary>
        public void UseItem(int slot) => _battle.UseItem(slot);

        /// <summary>Server chưa có chat trong trận.</summary>
        public void Say(string text) { }

        public void RequestMobMove() => _battle.RequestMobMove();

        public void Surrender() => _battle.Surrender();

        /// <summary>Tự đánh là việc của client; server không cần biết.</summary>
        public void StopAuto(int first, int second) { }

        public void Tick() => _battle.Tick();

        void OnStarted(BattleStart start, BattleStartInfo info)
        {
            Fighter me = start.Player;
            CharacterInfo c = _character?.Info;
            me.Name = _player?.name ?? c?.Character?.Name ?? "";
            me.Level = c?.Character != null ? c.Character.Level : _player?.level ?? 1;
            me.Element = _player != null ? _player.element : c?.Character?.Element ?? 0;
            Learned(me, _character?.Skills);
            if (_target != null)
            {
                if (start.Opponent.Sprite <= 0) start.Opponent.Sprite = _target.Sprite;
                start.Opponent.Iq = _target.Iq;
            }
            if (_character != null)
                foreach (ItemRow it in _character.Bag)
                    if (Potion(it.ItemId) is bool hp)
                        start.Items.Add(new BattleItem { Slot = it.Slot, ItemId = RemoteWorldSource.ClientItemId(it.ItemId), Quantity = it.Quantity, Potion = hp });
            Started?.Invoke(start);
        }

        /// <summary>Kỹ năng đã học, dùng được trong trận (gói Skills), với cấp.</summary>
        static void Learned(Fighter f, IReadOnlyList<SkillRow> rows)
        {
            var ids = new List<int>();
            var levels = new List<int>();
            if (rows != null)
                foreach (SkillRow s in rows)
                    if (s.Level > 0 && s.Usable)
                    {
                        ids.Add((int)s.Id);
                        levels.Add(s.Level);
                    }
            f.Skills = ids.ToArray();
            f.SkillLevels = levels.ToArray();
        }

        /// <summary>Bình dùng được trong trận (mã server): true hồi máu, false hồi nội lực, null không phải bình.</summary>
        static bool? Potion(uint serverId) =>
            Array.IndexOf(RemoteBattleSpec.HpPotions, serverId) >= 0 ? true : Array.IndexOf(RemoteBattleSpec.MpPotions, serverId) >= 0 ? false : (bool?)null;
    }
}
