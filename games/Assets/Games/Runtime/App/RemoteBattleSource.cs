using System;
using System.Collections.Generic;
using Games.Core.Arena;
using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Match3;

namespace Games
{
    /// <summary>
    /// Trận theo server (chế độ Online, bước 4 của docs/remake/client-server-plan.md): <see cref="RemoteBattleSession"/> đổi gói server thành
    /// sự kiện trận; lớp này điền những gì server không gửi trong BattleStart: tên, cấp, hệ, kỹ năng đã học của người chơi (CharacterInfo,
    /// Skills), túi bình dùng được trong trận (Bag), hình và IQ của quái (từ con quái trên bản đồ).
    /// </summary>
    public sealed class RemoteBattleSource : IBattleSource
    {
        readonly RemoteBattleSession _battle;
        readonly RemoteCharacter _character;
        BattleTarget _target;
        CharacterRecord _player;
        /// <summary>Màn trận đã vào (<see cref="Join"/>). Trước đó (hộp VS còn hiện) chưa ai nghe kết quả: giữ lại.</summary>
        bool _joined = true, _earlyTurn;
        readonly List<Action> _early = new List<Action>();

        public RemoteBattleSource(RemoteBattleSession battle, RemoteCharacter character)
        {
            _battle = battle ?? throw new ArgumentNullException(nameof(battle));
            _character = character;
            _battle.Started += OnStarted;
            _battle.Turn += mine =>
            {
                if (!_joined) _earlyTurn = true;
                Deliver(() => Turn?.Invoke(mine));
            };
            _battle.Moved += r => Deliver(() => Moved?.Invoke(r));
            _battle.Rejected += text => Rejected?.Invoke(text);
            _battle.TurnLost += () => Deliver(() => TurnLost?.Invoke());
            _battle.Heard += OnHeard;
        }

        public event Action<BattleStart> Started;
        public event Action<bool> Turn;
        public event Action<MoveResult> Moved;
        public event Action<string> Rejected;
        public event Action TurnLost;
        public event Action<string, int> Heard;

        /// <summary>Người đã chặn chat (danh sách chặn của Người chơi khác, game-server/docs/rules/social.md): câu của họ không hiện.</summary>
        public Func<ulong, bool> Muted;

        public RemoteBattleSession Battle => _battle;

        public void Challenge(BattleTarget target, CharacterRecord player)
        {
            _target = target;
            _player = player;
            if (target == null || !_battle.Challenge(target.Spawn)) Rejected?.Invoke(null);
        }

        /// <summary>
        /// Màn trận vào: giao những gì server gửi lúc hộp VS còn hiện (đòn tính giờ, gói hết trận khi boss chết hay chạy, bị đá khỏi
        /// trận), rồi lượt đầu. Trước đây các kết quả đó mất vì chưa có <c>BattleController</c> nghe, còn <see cref="RemoteBattleSession.Join"/>
        /// thôi không gửi lượt khi trận đã hết: màn trận chờ mãi (docs/app/battle-screen.md#kết-quả-tới-lúc-hộp-vs-còn-hiện).
        /// </summary>
        public void Join()
        {
            // Lượt đã chuyển lúc hộp VS (server bỏ lượt đầu của mình): lượt đầu không còn đúng, chỉ giao các lượt đã giữ theo thứ tự.
            bool firstTurn = !_earlyTurn;
            _joined = true;
            _earlyTurn = false;
            var early = _early.ToArray();
            _early.Clear();
            foreach (Action run in early) run();
            _battle.Join(firstTurn);
        }

        void Deliver(Action run)
        {
            if (_joined) run();
            else _early.Add(run);
        }

        public bool Swap(Move move) => _battle.Swap(move);

        public bool UseSkill(int skill) => _battle.UseSkill(skill);

        /// <summary><paramref name="slot"/>: <see cref="BattleItem.Slot"/> = ô túi bên server.</summary>
        public bool UseItem(int slot) => _battle.UseItem(slot);

        /// <summary>Trận khiêu chiến: gửi cho đối thủ (BattleChat). Trận quái: chỉ bong bóng trên máy mình.</summary>
        public void Say(string text) => _battle.Say(text);

        /// <summary>Mã người nói 0: câu của mình bị server từ chối (trống, quá nhanh): báo bên −1 để màn trận hiện thành thông báo.</summary>
        void OnHeard(BattleChatLine line)
        {
            if (line.From == DuelMessages.ChatRefusedFrom)
            {
                Heard?.Invoke(line.Text, -1);
                return;
            }
            if (Muted != null && Muted(line.From)) return;
            Heard?.Invoke(line.Text, line.Side);
        }

        public void RequestMobMove() => _battle.RequestMobMove();

        public void Surrender() => _battle.Surrender();

        /// <summary>Tự đánh là việc của client; server không cần biết.</summary>
        public void StopAuto(int first, int second) { }

        public void Tick() => _battle.Tick();

        public bool Behind => _battle.Behind;

        void OnStarted(BattleStart start, BattleStartInfo info)
        {
            _joined = false;
            _earlyTurn = false;
            _early.Clear();
            WatchStartInfo watch = _battle.Watching;
            if (watch != null && watch.Battle == info)
            {
                Watch(start, watch);
                Started?.Invoke(start);
                return;
            }
            Fighter me = start.Player;
            CharacterInfo c = _character?.Info;
            me.Name = _player?.name ?? c?.Character?.Name ?? "";
            me.Level = c?.Character != null ? c.Character.Level : _player?.level ?? 1;
            me.Element = (Element)(_player != null ? _player.element : c?.Character?.Element ?? 0);
            Learned(me, _character?.Skills);
            DuelStartInfo duel = _battle.Duel;
            if (duel != null && duel.Battle == info)
            {
                Duel(start, duel);
                Started?.Invoke(start);
                return;
            }
            if (_target != null)
            {
                if (start.Opponent.Sprite <= 0) start.Opponent.Sprite = _target.Sprite;
                start.Opponent.Iq = _target.Iq;
            }
            // Thập Nhị Ải: server từ chối mọi vật phẩm.
            if (_character != null && start.Trial == null)
                foreach (ItemRow it in _character.Bag)
                    if (Potion(it.ItemId) is bool hp)
                        start.Items.Add(new BattleItem { Slot = it.Slot, ItemId = ServerItemIds.ClientItemId(it.ItemId), Quantity = it.Quantity, Potion = hp });
            Started?.Invoke(start);
        }

        /// <summary>
        /// Khiêu chiến (game-server/docs/rules/arena.md): đối thủ là người chơi (vẽ bằng đồ đang mặc, như trên bản đồ), không đoán kỹ năng
        /// như quái; "Không dùng kỹ năng" thì hộp Kỹ năng trống [Đo DT2]. Túi trận trống vì <see cref="OnStarted"/> trả về trước vòng
        /// thêm bình (server chặn bình trong trận khiêu chiến); hàm này không đụng túi.
        /// </summary>
        static void Duel(BattleStart start, DuelStartInfo duel)
        {
            Fighter foe = start.Opponent;
            foe.IsMob = false;
            foe.Name = duel.Foe.Name;
            foe.Level = duel.Foe.Level;
            foe.Element = (Element)duel.Foe.Element;
            foe.Look = RemotePlayerFeed.Look(duel.Foe);
            foe.Skills = new FighterSkill[0];
            foe.Sprite = 0;
            foe.Iq = 0;
            if (duel.Flags.NoSkills) start.Player.Skills = new FighterSkill[0];
        }

        /// <summary>
        /// Xem trận (game-server/docs/rules/arena.md#xem-trận): bên trái là người mời, bên phải người được mời, cả hai vẽ bằng đồ đang mặc
        /// như trên bản đồ (ảnh DT1 <c>xem-tran</c>: tên, cấp hai bên, nhân vật thật). Không kỹ năng, không túi: người xem không đi nước nào.
        /// </summary>
        static void Watch(BattleStart start, WatchStartInfo w)
        {
            Player(start.Player, w.A);
            Player(start.Opponent, w.B);
            start.TurnLeft = w.TurnLeft;
        }

        static void Player(Fighter f, Games.Core.Players.PlayerInfo p)
        {
            f.IsMob = false;
            f.Name = p.Name;
            f.Level = p.Level;
            f.Element = (Element)p.Element;
            f.Look = RemotePlayerFeed.Look(p);
            f.Skills = new FighterSkill[0];
            f.Sprite = 0;
            f.Iq = 0;
        }

        /// <summary>Kỹ năng đã học, dùng được trong trận (gói Skills), với cấp.</summary>
        static void Learned(Fighter f, IReadOnlyList<SkillRow> rows)
        {
            var skills = new List<FighterSkill>();
            if (rows != null)
                foreach (SkillRow s in rows)
                    if (s.Level > 0 && s.Usable)
                        skills.Add(new FighterSkill((int)s.Id, s.Level));
            f.Skills = skills.ToArray();
        }

        /// <summary>Bình dùng được trong trận (mã server): true hồi máu, false hồi nội lực, null không phải bình.</summary>
        static bool? Potion(uint serverId) =>
            RemoteBattleSpec.HpPotions.IndexOf(serverId) >= 0 ? true : RemoteBattleSpec.MpPotions.IndexOf(serverId) >= 0 ? false : (bool?)null;
    }
}
