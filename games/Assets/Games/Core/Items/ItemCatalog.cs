using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Games.Core.Common;
using Games.Core.Text;

namespace Games.Core.Items
{
    public sealed class ItemDef
    {
        public int id, type, icon = -1, graphic = -1, elementBits, level = 1, gender = ItemSpec.AnyGender, stack = 1, durability, hammers = -1;
        public string name = "", description = "";

        public bool IsEquipment => ItemCatalog.EquipKind(type) >= 0;
        public bool Stackable => stack > 1;
    }

    public sealed class ItemStack
    {
        public int ItemId, Quantity = 1, Durability = -1, Element, Plus;
        public Quality Quality = Quality.None;
        /// <summary>Độ bền tối đa server gửi (chế độ Online); 0 thì theo bảng của game (<see cref="ItemDef.durability"/>).</summary>
        public int MaxDurability;
        public bool Locked;
        public bool SetInfo;
        public int MatchPercent, SetAttack, SetHp, Set2Attack, Set2Hp, SetId;
        public string Uid = "";
        /// <summary>Hạn dùng, chỉ cải trang có (chế độ Online); mặc định vĩnh viễn.</summary>
        public CostumeTerm Term;
        /// <summary>Tên server gửi kèm số ngày ("Ninja Ảnh Sát (7 ngày)") của cải trang trong thư, trên chợ; "" thì theo bảng vật phẩm.</summary>
        public string Named = "";
        public List<KeyValuePair<int, int>> Stats = new List<KeyValuePair<int, int>>();

        /// <summary>Số lỗ đã đục (0 tới <see cref="Smith.GemSpec.MaxHoles"/>), docs/remake/bao-thach-plan.md.</summary>
        public int Holes;

        /// <summary>Số sao đã nâng (0 tới <see cref="Smith.GemSpec.MaxStars"/>).</summary>
        public int Stars;

        /// <summary>Đá đã khảm theo thứ tự lỗ; lỗ trống là <see cref="GemSocket.Empty"/>. Ít phần tử hơn <see cref="Holes"/> thì các lỗ sau trống.</summary>
        public List<GemSocket> Gems = new List<GemSocket>();

        /// <summary>Độ bền tối đa của món: của server nếu có, không thì của bảng vật phẩm.</summary>
        public int MaxDurabilityOf(ItemDef? d) => MaxDurability > 0 ? MaxDurability : d?.durability ?? 0;

        public ItemStack Clone()
        {
            var c = (ItemStack)MemberwiseClone();
            c.Stats = new List<KeyValuePair<int, int>>(Stats);
            c.Gems = new List<GemSocket>(Gems);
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

        public ItemDef? Get(int id) => _items.TryGetValue(id, out ItemDef d) ? d : null;

        public string Name(int id) => Get(id)?.name ?? L.F("item.info.unknown_name", ("id", id));

        readonly HashSet<int> _remembered = new HashSet<int>();

        /// <summary>
        /// Ghi một món bảng của game không có (đồ mẫu, món mới của server) để cửa sổ hiện đúng tên server gửi. Món đã có thì
        /// giữ nguyên.
        /// </summary>
        [return: NotNullIfNotNull("def")]
        public ItemDef? Remember(ItemDef? def)
        {
            if (def == null) return null;
            if (_items.TryGetValue(def.id, out ItemDef d)) return d;
            _items[def.id] = def;
            _remembered.Add(def.id);
            return def;
        }

        /// <summary>
        /// Như <see cref="Remember(ItemDef)"/> cho món không rõ loại: không icon, không hình, không phải trang bị. Món đã ghi
        /// bằng hàm này mà nay thấy cả chồng thì cho xếp chồng.
        /// </summary>
        public ItemDef Remember(int id, string name, bool stackable)
        {
            if (_items.TryGetValue(id, out ItemDef d))
            {
                if (stackable && d.stack <= 1 && _remembered.Contains(id)) d.stack = 999;
                return d;
            }
            return Remember(new ItemDef { id = id, type = -1, name = name ?? "", stack = stackable ? 999 : 1 });
        }

        public bool HasStat(int stat) => _statFormats.ContainsKey(stat);

        /// <summary>Đơn vị ngay sau số trong mẫu chỉ số ("%" với "#% chí mạng"), rỗng khi chỉ số là điểm.</summary>
        public string StatUnit(int stat)
        {
            if (!_statFormats.TryGetValue(stat, out string f) || string.IsNullOrEmpty(f)) return "";
            int at = f.IndexOf('#');
            return at >= 0 && at + 1 < f.Length && f[at + 1] == '%' ? "%" : "";
        }

        public string StatText(int stat, int value)
        {
            string number = (value >= 0 ? "+ " : "- ") + Math.Abs(value).ToString(CultureInfo.InvariantCulture);
            if (!_statFormats.TryGetValue(stat, out string f) || string.IsNullOrEmpty(f)) return L.F("item.stat.unknown", ("number", number), ("stat", stat));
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
                        hammers = p.Length >= 13 ? N(12) : -1,
                    };
                    c._items[d.id] = d;
                }
                else throw new FormatException("Dòng bảng vật phẩm sai: " + line);
            }
            return c;
        }
    }
}
