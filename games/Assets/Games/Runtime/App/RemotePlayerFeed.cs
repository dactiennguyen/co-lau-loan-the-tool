using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Clan;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Players;

namespace Games
{
    /// <summary>
    /// Người chơi khác của server cho một bản đồ (chế độ Online, bước 5): mỗi lần <see cref="Poll"/> so danh sách của
    /// <see cref="RemotePlayers"/> với lần trước để ra người vào, người ra, người đi (đóng dấu giờ lúc thấy).
    /// <list type="bullet">
    /// <item>Người đang trong trận coi như rời bản đồ, hết trận thì hiện lại (game gốc ẩn người trong trận,
    /// game-server/docs/rules/multiplayer.md). <see cref="Away"/> cho biết người vừa báo rời là đang trong trận hay đã đi hẳn.</item>
    /// <item>Server gửi chỗ chân (đơn vị server); <see cref="MapPlayer"/> giữ góc trên trái nên đổi bằng
    /// <see cref="Left"/>/<see cref="Top"/>.</item>
    /// <item>Hình theo ngoại hình (giới, mặt, tóc, da, màu tóc), đồ và thú cưng đang mặc (<see cref="PlayerLook"/>). Đồ hay
    /// thú đổi (PlayerLook) thì báo lại người đó trong danh sách vào; <c>MapPlayerLayer</c> dựng lại hình, giữ chỗ đang đi.</item>
    /// <item>Máu, máu tối đa (Players, PlayerHp) chép vào <see cref="MapPlayer.Hp"/>, <see cref="MapPlayer.HpMax"/> mỗi lần hỏi: ô chọn
    /// và dòng mục tiêu đọc từ đó.</item>
    /// <item>Thẻ sứ quân trên đầu theo ClanTags (<see cref="IClanService.TagOf"/>): thẻ đổi thì cũng báo lại người đó.</item>
    /// </list>
    /// </summary>
    public sealed class RemotePlayerFeed : IPlayerFeed, IPlayerAway
    {
        readonly RemotePlayers _remote;
        readonly int _map;
        readonly Dictionary<ulong, MapPlayer> _shown = new Dictionary<ulong, MapPlayer>();
        readonly List<ulong> _gone = new List<ulong>();
        readonly Dictionary<ulong, PlayerLook> _looks = new Dictionary<ulong, PlayerLook>();
        readonly IClanService _clan;
        int _version = int.MinValue, _tagsVersion = int.MinValue;

        /// <param name="clan">thẻ sứ quân của người khác; null: không vẽ thẻ.</param>
        public RemotePlayerFeed(RemotePlayers remote, int map, IClanService clan = null)
        {
            _remote = remote ?? throw new ArgumentNullException(nameof(remote));
            _map = map;
            _clan = clan;
        }

        /// <summary>Chỗ chân x của server → góc trái của <see cref="MapPlayer"/> (đơn vị server).</summary>
        public static int Left(int feetX) => (int)Math.Round(feetX - PhysicsSpec.Width / 2 / MapSpec.ClientPerServer, MidpointRounding.AwayFromZero);

        /// <summary>Chỗ chân y của server → đỉnh của <see cref="MapPlayer"/> (đơn vị server).</summary>
        public static int Top(int feetY) => (int)Math.Round(feetY - PhysicsSpec.Height / MapSpec.ClientPerServer, MidpointRounding.AwayFromZero);

        /// <summary>Danh sách của server đang là của bản đồ này (chưa biết bản đồ, giữa gói Map và Zone, thì coi như phải).</summary>
        bool Here => _remote.Map < 0 || _remote.Map == _map;

        bool Visible(PlayerInfo p) => !p.Battle && p.Id <= int.MaxValue && Here;

        public bool Away(int id) => id >= 0 && Here && _remote.Players.TryGetValue((ulong)id, out PlayerInfo p) && p.Battle;

        public void Poll(long nowMs, List<MapPlayer> entered, List<PlayerMove> moved, List<int> left)
        {
            int tags = _clan?.TagsVersion ?? 0;
            if (_remote.Version == _version && tags == _tagsVersion) return;
            _version = _remote.Version;
            _tagsVersion = tags;
            _gone.Clear();
            foreach (KeyValuePair<ulong, MapPlayer> kv in _shown)
                if (!_remote.Players.TryGetValue(kv.Key, out PlayerInfo p) || !Visible(p)) _gone.Add(kv.Key);
            foreach (ulong id in _gone)
            {
                _shown.Remove(id);
                _looks.Remove(id);
                left.Add((int)id);
            }
            foreach (PlayerInfo p in _remote.Players.Values)
            {
                if (!Visible(p)) continue;
                int x = Left(p.X), y = Top(p.Y);
                if (!_shown.TryGetValue(p.Id, out MapPlayer m))
                {
                    m = Make(p, x, y);
                    m.Look.clan = _clan?.TagOf(p.Id);
                    _shown[p.Id] = m;
                    _looks[p.Id] = p.Look;
                    entered.Add(m);
                    continue;
                }
                bool restyle = false;
                if (!_looks.TryGetValue(p.Id, out PlayerLook seen) || !ReferenceEquals(seen, p.Look))
                {
                    _looks[p.Id] = p.Look;
                    CharacterRecord look = Look(p);
                    if (!SameLook(m.Look, look))
                    {
                        look.clan = m.Look.clan;
                        m.Look = look;
                        restyle = true;
                    }
                }
                ClanTag tag = _clan?.TagOf(p.Id);
                if (!RemoteClan.SameTag(m.Look.clan, tag))
                {
                    m.Look.clan = tag;
                    restyle = true;
                }
                if (restyle) entered.Add(m);
                m.Look.level = p.Level;
                (m.Hp, m.HpMax) = (HpOf(p.Hp), HpOf(p.HpMax));
                if (m.X == x && m.Y == y && m.State == p.State && m.FacingRight == p.FacingRight) continue;
                (m.X, m.Y, m.State, m.FacingRight) = (x, y, p.State, p.FacingRight);
                moved.Add(new PlayerMove { Id = m.Id, X = x, Y = y, State = p.State, FacingRight = p.FacingRight, TimeMs = nowMs });
            }
        }

        // docs/app/map-players.md#đồ-người-khác
        public static CharacterRecord Look(PlayerInfo p)
        {
            var block = new CharacterBlock { Name = p.Name, Element = p.Element, Level = p.Level, Appearance = p.Appearance };
            CharacterRecord c = RemoteAuthService.ToRecord(block, "");
            PlayerLook l = p.Look ?? new PlayerLook();
            c.pet = PetSpec.Valid(l.Pet) ? l.Pet : 0;
            c.hat = Math.Max(0, l.Hat);
            // Cải trang đến trong trường áo (game-server/docs/rules/items.md#cải-trang).
            c.costume = CostumeSpec.IsSheet(l.Clothing) ? l.Clothing : CostumeSpec.None;
            c.clothing = c.costume != CostumeSpec.None ? 0 : Math.Max(0, l.Clothing);
            c.weapon = Math.Max(0, l.Weapon);
            c.wing = Math.Max(WingSpec.None, l.Wing);
            c.aura = l.Aura;
            c.weaponLevel = l.WeaponPlus;
            c.weaponElement = l.WeaponElement;
            c.hideHat = l.HideHat;
            c.title = Math.Max(0, l.Title);
            return c;
        }

        public static bool SameLook(CharacterRecord a, CharacterRecord b) =>
            (a.pet, a.hat, a.clothing, a.weapon, a.wing, a.aura, a.weaponLevel, a.weaponElement, a.hideHat, a.title, a.costume)
            == (b.pet, b.hat, b.clothing, b.weapon, b.wing, b.aura, b.weaponLevel, b.weaponElement, b.hideHat, b.title, b.costume);

        static MapPlayer Make(PlayerInfo p, int x, int y) =>
            new MapPlayer
            {
                Id = (int)p.Id, Look = Look(p), X = x, Y = y, State = p.State, FacingRight = p.FacingRight, Hp = HpOf(p.Hp), HpMax = HpOf(p.HpMax),
            };

        static int HpOf(uint wire) => wire > int.MaxValue ? int.MaxValue : (int)wire;
    }
}
