using System;
using System.Collections.Generic;
using System.Globalization;
using Games.Core.Specs;

namespace Games.Core.Items
{
    public sealed class ItemDef
    {
        public int id, type, icon = -1, graphic = -1, elementBits, level = 1, gender = ItemSpec.AnyGender, stack = 1, durability;
        public string name = "", description = "";

        public bool IsEquipment => ItemCatalog.EquipKind(type) >= 0;
        public bool Stackable => stack > 1;
    }

    public sealed class ItemStack
    {
        public int ItemId, Quantity = 1, Durability = -1, Element, Plus, Quality;
        public bool Locked;
        public string Uid = "";
        public List<KeyValuePair<int, int>> Stats = new List<KeyValuePair<int, int>>();

        public string PhaseKey => string.IsNullOrEmpty(Uid) ? ItemId.ToString(CultureInfo.InvariantCulture) : Uid;

        public ItemStack Clone()
        {
            var c = (ItemStack)MemberwiseClone();
            c.Stats = new List<KeyValuePair<int, int>>(Stats);
            return c;
        }

        public ItemStack Stat(int stat, int value)
        {
            Stats.Add(new KeyValuePair<int, int>(stat, value));
            return this;
        }
    }

    public sealed class ItemCatalog
    {
        public static string TypeName(int type) =>
            ItemSpec.TypeNames.TryGetValue(type, out string name) ? name : ItemSpec.DefaultTypeName;

        public static int EquipKind(int type) => ItemSpec.EquipSlots.TryGetValue(type, out int slot) ? slot : -1;

        readonly Dictionary<int, ItemDef> _items = new Dictionary<int, ItemDef>();
        readonly Dictionary<int, string> _statFormats = new Dictionary<int, string>();

        public int Count => _items.Count;
        public IEnumerable<ItemDef> All => _items.Values;

        public ItemDef Get(int id) => _items.TryGetValue(id, out ItemDef d) ? d : null;

        public string Name(int id) => Get(id)?.name ?? "Vật phẩm " + id;

        public string StatText(int stat, int value)
        {
            string number = (value >= 0 ? "+ " : "- ") + Math.Abs(value).ToString(CultureInfo.InvariantCulture);
            if (!_statFormats.TryGetValue(stat, out string f) || string.IsNullOrEmpty(f)) return number + " (chỉ số " + stat + ")";
            int at = f.IndexOf('#');
            return at < 0 ? number + " " + f : f.Substring(0, at) + number + f.Substring(at + 1);
        }

        public static ItemCatalog Parse(string text)
        {
            var c = new ItemCatalog();
            if (string.IsNullOrEmpty(text)) return c;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                string[] p = line.Split('\t');
                if (p[0] == "S" && p.Length >= 3 && int.TryParse(p[1], out int stat)) c._statFormats[stat] = p[2];
                else if (p[0] == "I" && p.Length >= 12)
                {
                    int N(int i) => int.Parse(p[i], CultureInfo.InvariantCulture);
                    var d = new ItemDef
                    {
                        id = N(1),
                        type = N(2),
                        icon = N(3),
                        graphic = N(4),
                        elementBits = N(5),
                        level = N(6),
                        gender = N(7),
                        stack = N(8),
                        durability = N(9),
                        name = p[10],
                        description = p[11].Replace("\\n", "\n"),
                    };
                    c._items[d.id] = d;
                }
                else throw new FormatException("Dòng bảng vật phẩm sai: " + line);
            }
            return c;
        }
    }
}
