using System;
using System.Collections.Generic;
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
        public bool flies;
        public ClanTag? clan;

        public CharacterRecord Clone()
        {
            var c = (CharacterRecord)MemberwiseClone();
            c.appearance = appearance?.Clone();
            if (clan != null) c.clan = new ClanTag { id = clan.id, name = clan.name, icon = clan.icon, role = clan.role };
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

        // docs/app/character-sprites.md#tên-và-thẻ-sứ-quân-trên-đầu
        public static readonly IReadOnlyList<string> RoleNames =
            new TextList("clan.role.soldier", "clan.role.elite", "clan.role.commander", "clan.role.strategist", "clan.role.leader");

        public bool Visible => id > 0;

        public string RoleName => role >= 0 && role < RoleNames.Count ? RoleNames[role] : "";
    }
}
