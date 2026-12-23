using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Pet;
using Games.Core.Players;

namespace Games.Dev
{
    public sealed class MockPlayers : IPlayerFeed
    {
        public static int Count = MockPlayersSpec.DefaultCount;
        /// <summary>Mock danh hiệu trên đầu (docs/app/character-sprites.md#danh-hiệu-trên-đầu): người thứ i đeo <c>TitleIds[Titles − 1 + i]</c> (quay
        /// vòng), 0 = không ai đeo.</summary>
        public static int Titles;
        /// <summary>Mọi danh hiệu của game (docs/remake/title-art.md#8-gắn-vào-game).</summary>
        public static readonly int[] TitleIds = { 723, 724, 725, 726, 804, 805, 806, 807, 808, 809, 810, 811, 812, 813, 814, 815 };
        /// <summary>Mock cải trang của người khác (game-server/docs/rules/items.md#cải-trang): true thì ba người đầu mặc ba bộ, người thứ tư
        /// đang Ẩn Cải Trang (server gửi áo thường như người không mặc).</summary>
        public static bool Costumes;
        /// <summary>Mock sứ quân của người khác (Tranh Bá, màu tên): true thì người chẵn ở sứ quân 1 (cùng mình khi mock <c>tag=N</c>), người lẻ
        /// ở sứ quân 2.</summary>
        public static bool Clans;

        public static ClanTag ClanOf(int i) => !Clans ? null
            : i % 2 == 0 ? new ClanTag { id = 1, name = "SuQuanA", icon = 3 } : new ClanTag { id = 2, name = "BachHoDuong", icon = 7 };

        public static int CostumeOf(int i) => Costumes && i < 3 ? 140700 + 100 * i : CostumeSpec.None;

        readonly MapData _map;
        readonly List<MapPlayer> _players = new List<MapPlayer>();
        bool _sent;
        long _lastMove = long.MinValue;

        public MockPlayers(MapData map)
        {
            _map = map;
            int n = System.Math.Min(Count, MockPlayersSpec.Names.Length);
            for (int i = 0; i < n; i++) _players.Add(Make(i));
        }

        public IReadOnlyList<MapPlayer> List => _players;

        MapPlayer Make(int i)
        {
            int x = System.Math.Max(0, _map.x + MockPlayersSpec.OffsetX[i]);
            int y = GroundTop(x, _map.y);
            var look = new CharacterRecord
            {
                name = MockPlayersSpec.Names[i],
                level = MockPlayersSpec.Level[i],
                element = MockPlayersSpec.Element[i],
                hat = MockPlayersSpec.Hat[i],
                clothing = MockPlayersSpec.Clothing[i],
                weapon = MockPlayersSpec.Weapon[i],
                weaponLevel = MockPlayersSpec.WeaponPlus[i],
                weaponElement = MockPlayersSpec.WeaponElement[i],
                wing = MockPlayersSpec.Wing[i],
                aura = MockPlayersSpec.Aura[i],
                pet = MockPlayersSpec.Pet[i],
                costume = CostumeOf(i),
                title = Titles > 0 ? TitleIds[(Titles - 1 + i) % TitleIds.Length] : 0,
                clan = ClanOf(i),
            };
            look.appearance.gender = MockPlayersSpec.Gender[i];
            return new MapPlayer
            {
                Id = MockPlayersSpec.FirstId + i, Look = look, X = x, Y = y, State = PlayerTrackSpec.Stand, FacingRight = i % 2 == 0,
                Hp = MockPlayersSpec.Hp[i], HpMax = MockPlayersSpec.HpMax[i],
            };
        }

        int GroundTop(int serverX, int serverY)
        {
            float cx = MapPlayer.FeetX(MapPlayer.Client(serverX)), cy = MapPlayer.Client(serverY);
            int ground = PetPlacement.GroundBelow(_map.layout, (int)cx, (int)cy);
            if (ground == PetPlacement.NoGround) return serverY;
            return (int)System.Math.Floor((ground - PhysicsSpec.Height) / MapSpec.ClientPerServer);
        }

        public void Poll(long nowMs, List<MapPlayer> entered, List<PlayerMove> moved, List<int> left)
        {
            if (!_sent)
            {
                entered.AddRange(_players);
                _sent = true;
                _lastMove = nowMs - nowMs % MockPlayersSpec.MoveEveryMs;
                return;
            }
            for (long t = _lastMove + MockPlayersSpec.MoveEveryMs; t <= nowMs; t += MockPlayersSpec.MoveEveryMs)
            {
                _lastMove = t;
                for (int i = 0; i < _players.Count; i++)
                    if (MockPlayersSpec.Walks[i]) moved.Add(Walk(_players[i], t));
            }
        }

        static PlayerMove Walk(MapPlayer p, long t)
        {
            long step = t / MockPlayersSpec.MoveEveryMs;
            int span = MockPlayersSpec.WalkRange / MockPlayersSpec.WalkStep;
            int phase = (int)(step % (2 * span));
            bool right = phase < span;
            int offset = (right ? phase : 2 * span - phase) * MockPlayersSpec.WalkStep;
            return new PlayerMove { Id = p.Id, X = p.X + offset, Y = p.Y, State = PlayerTrackSpec.Run, FacingRight = right, TimeMs = t };
        }
    }
}
