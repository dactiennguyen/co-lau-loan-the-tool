using System;
using System.Collections.Generic;
using Games.Core.Clan;
using Games.Core.Text;

namespace Games.Core.Common
{
    // Bản ghi ngoại hình nhân vật dùng chung: tài khoản (Auth), người chơi trên bản đồ (Players), bên trong trận (Battle), đồ mặc (Items).
    [Serializable]
    public sealed class Appearance
    {
        public int gender;
        public int face;
        public int hair;
        public int skin;
        public int hairTint;
        public int element;

        public Appearance Clone() => (Appearance)MemberwiseClone();
    }

    [Serializable]
    public sealed class CharacterRecord
    {
        public string name = "";
        public int level = 1;
        public string serverId = "";
        public int element;
        public Appearance? appearance = new Appearance();
        public int hat, clothing, weapon;
        public bool hideHat;
        public int weaponLevel, weaponElement;
        public int wing, aura, pet;
        /// <summary>Mã tấm cải trang (<see cref="Games.Core.Art.CostumeSpec"/>), 0 = không mặc: vẽ thay thân, mặt, tóc/nón, áo
        /// (docs/app/character-sprites.md#cải-trang).</summary>
        public int costume;
        /// <summary>Ẩn Cải Trang của chính mình (người khác: server gửi thẳng hình đồ thường).</summary>
        public bool hideCostume;
        public bool flies;
        public ClanTag? clan;
        /// <summary>Mã món danh hiệu đang đeo, còn hạn (0 = không có): vẽ trên đầu, dòng 3 của hộp VS (giao thức 13,
        /// game-server/docs/rules/arena.md#danh-hiệu).</summary>
        public int title;

        public CharacterRecord Clone()
        {
            var c = (CharacterRecord)MemberwiseClone();
            c.appearance = appearance?.Clone();
            if (clan != null) c.clan = new ClanTag { id = clan.id, name = clan.name, icon = clan.icon, role = clan.role, honor = clan.honor };
            return c;
        }
    }

    [Serializable]
    public sealed class ClanTag
    {
        public int id;
        public string name = "";
        public int icon;
        public int role;
        /// <summary>Sứ quân có Uy danh đang có tác dụng (byte danh của ClanTags, giao thức 12): cờ viền vàng, tên vàng; Chủ soái thêm
        /// danh hiệu "Danh tướng". Chỉ có ở remake (docs/app/character-sprites.md#uy-danh-trên-thẻ-remake).</summary>
        public bool honor;

        // docs/app/character-sprites.md#tên-và-thẻ-sứ-quân-trên-đầu
        public static readonly IReadOnlyList<string> RoleNames =
            new TextList("clan.role.soldier", "clan.role.elite", "clan.role.commander", "clan.role.strategist", "clan.role.leader");

        public bool Visible => id > 0;

        public string RoleName => role >= 0 && role < RoleNames.Count ? RoleNames[role] : "";

        /// <summary>Chủ soái của sứ quân có Uy danh: thẻ thêm danh hiệu "Danh tướng".</summary>
        public bool HonoredLeader => honor && role == (int)ClanRole.Leader;
    }
}
