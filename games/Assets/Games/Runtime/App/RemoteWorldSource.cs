using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Character;
using Games.Core.Clan;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Open;
using Games.Core.Players;
using Games.Core.Skills;
using Games.Core.Text;
using Games.Core.Welfare;
using Games.UI;
using Games.UI.Screens;

namespace Games
{
    /// <summary>
    /// Nguồn dữ liệu HUD của chế độ Online (bước 3 của docs/remake/client-server-plan.md). Chỉ số, tiền, túi đồ, đồ đang
    /// mặc, độ bền lấy từ <see cref="RemoteCharacter"/>; mặc, cởi, dùng, vứt, sửa, xếp túi, cộng điểm, học kỹ năng gửi lên server và
    /// trả chuỗi rỗng (kết quả về bằng gói Bag/BagSlots/Equipment/CharacterInfo/Skills, lỗi về bằng Notice). Người chơi khác lấy từ
    /// <see cref="RemotePlayers"/> (bước 5), Bản đồ thế giới từ <see cref="World"/>. Phần chưa nối (thư, chợ) dùng nguồn giả nếu bản build có (<c>CLLT_MOCK</c>), không thì báo
    /// "Chưa nối máy chủ".
    /// </summary>
    public sealed class RemoteWorldSource : IWorldDataSource
    {
        public static string NotConnected => L.T("common.error.not_connected");
        public static string Lost => L.T("common.error.lost_connection");

        /// <summary>Thứ tự tiềm năng của client (<see cref="AttributeSpec.Names"/>: Cường Lực, Nội Lực, Thân Pháp, Thể Lực) → của
        /// server (Cường Lực, Thân Pháp, Nội Lực, Thể Lực).</summary>
        static readonly int[] ServerAttribute = { 0, 2, 1, 3 };

        /// <summary>Ô trang bị của server (0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền, 6 thú cưng, 7 cánh, 8 cải trang) → ô của
        /// client (<see cref="ItemSpec.EquipSlots"/>: 4 vũ khí, 1 áo, 0 nón, 8 giày, 5 nhẫn, 9 dây chuyền, 7 thú, 6 cánh, 2 cải trang): món mặc
        /// mà catalog không biết, loại đồ của hộp chọn loại.</summary>
        static readonly int[] ClientKind = { 4, 1, 0, 8, 5, 9, 7, 6, 2 };

        readonly RemoteCharacter _ch;
        readonly RemotePlayers _players;
        readonly IWorldDataSource _mock;
        readonly Dictionary<int, int> _wornSlot = new Dictionary<int, int>();

        /// <param name="players">người chơi khác của server (bước 5); null thì dùng người giả của <paramref name="mock"/>.</param>
        public RemoteWorldSource(RemoteCharacter character, IWorldDataSource mock, RemotePlayers players = null)
        {
            _ch = character ?? throw new ArgumentNullException(nameof(character));
            _mock = mock;
            _players = players;
        }

        static ItemCatalog Cat => ItemArt.Catalog;

        /// <summary>Độ bền tối đa mặc định của trang bị bên server (game-server/docs/rules/items.md#độ-bền).</summary>
        const int ServerDurability = 60;

        /// <summary>
        /// Đồ mẫu 1–4 của server (data/world.toml, [[item]] 1–4): bảng của game không có nên dựng ở đây cho cửa sổ túi biết
        /// món nào dùng, món nào mặc. Loại theo <see cref="ItemSpec.TypeNames"/> (20 bình, 2 vũ khí, 1 áo); sửa bằng 1 búa
        /// như luật Repair của server.
        /// </summary>
        static ItemDef ServerTemplate(int id, string name)
        {
            switch (id - ServerItemIds.ServerOnlyBase)
            {
                case 1:
                    return new ItemDef { id = id, type = 20, icon = ItemSpec.SampleIcon.HpPotion, name = name ?? "", stack = 99 };
                case 2:
                    return new ItemDef { id = id, type = 20, icon = ItemSpec.SampleIcon.MpPotion, name = name ?? "", stack = 99 };
                case 3:
                    return new ItemDef { id = id, type = 2, icon = ItemSpec.SampleIcon.WoodenSword, name = name ?? "", durability = ServerDurability, hammers = 1 };
                case 4:
                    return new ItemDef { id = id, type = 1, icon = ItemSpec.SampleIcon.ClothArmor, name = name ?? "", durability = ServerDurability, hammers = 1 };
                default:
                    return null;
            }
        }

        public void Seed(HudState s)
        {
            _mock?.Seed(s);
            s?.Friends.Clear(); // bạn bè từ server (bước 6, gói Friends), không dùng bạn mẫu của nguồn giả
        }

        public void Fill(HudState s, CharacterRecord c)
        {
            // Chat lấy từ server (bước 5): giữ nguyên, không để tin mẫu của nguồn giả chen vào.
            var chat = _players != null && s != null ? new List<ChatState.ChatLine>(s.Chat.Lines) : null;
            _mock?.Fill(s, c);
            if (chat != null)
            {
                s.Chat.Lines.Clear();
                s.Chat.Lines.AddRange(chat);
            }
            // Tab Giftcode đã nối server (bước 6) nhưng server chưa gửi danh sách mã: không hiện mã mẫu của nguồn giả.
            s?.Welfare.GiftCodes.Clear();
            // Điểm danh, Quà thăng cấp, Quà online, chấm đỏ Phúc lợi của server (bước 6) thay dữ liệu mẫu; tab server chưa có giữ như cũ.
            ApplyWelfare(s);
            // Bảng phí đập của nguồn giả không dùng ở Online: hỏi server (một lần mỗi phiên), Apply đổ vào khi có.
            if (Opener != null)
            {
                s?.Items.OpenFees.Clear();
                s?.Items.Choosers.Clear();
                s?.Items.Pickers.Clear();
                Opener.EnsureFees();
            }
            Apply(s, c);
        }

        /// <summary>Gói nhân vật/túi đồ tới: đổ như <see cref="Apply"/>, luôn true.</summary>
        public bool ApplyCharacter(HudState s, CharacterRecord c)
        {
            Apply(s, c);
            return true;
        }

        /// <summary>Đổ bản mới nhất của server vào <paramref name="s"/> và nhân vật <paramref name="c"/> (cấp, tên, hình đồ mặc).</summary>
        public void Apply(HudState s, CharacterRecord c)
        {
            if (s == null) return;
            CharacterInfo info = _ch.Info;
            s.Character.Id = (long)Math.Min(_ch.SelfId, long.MaxValue);
            if (info != null)
            {
                s.Character.Hp = info.Hp;
                s.Character.MaxHp = info.MaxHp;
                s.Character.ExpPercent = info.ExpNext > 0 ? (float)(info.Exp * 100.0 / info.ExpNext) : 0;
                s.Character.GoldBar = (long)Math.Min(info.GoldBar, long.MaxValue);
                s.Character.GoldBarCap = (long)Math.Min(info.GoldBarCap, long.MaxValue);
                s.Money.Xu = (long)info.Xu;
                s.Money.Kim = (long)info.Kim;
                s.Character.Potential = (int)info.Potential;
                s.Character.SkillPoints = (int)info.SkillPoints;
                s.Character.Attributes = new int[4];
                for (int i = 0; i < 4; i++) s.Character.Attributes[i] = (int)info.Attributes[ServerAttribute[i]];
                s.Character.Stats.Clear();
                void Stat(string name, string value) => s.Character.Stats.Add(new KeyValuePair<string, string>(name, value));
                string N(uint v) => v.ToString(CultureInfo.InvariantCulture);
                Stat(L.T("self.stat.strength"), N(info.Attributes[0]));
                Stat(L.T("self.stat.agility"), N(info.Attributes[1]));
                Stat(L.T("self.stat.attack"), N(info.Attack));
                Stat(L.T("self.stat.accuracy"), N(info.Accuracy));
                Stat(L.T("self.stat.hp"), N(info.MaxHp));
                // Danh vọng là dòng 6 cột trái (bảng chia đôi, nửa đầu bên trái): cột phải giữ đúng 5 dòng như game gốc [project đặt].
                Stat(L.T("self.stat.fame"), N(info.Fame));
                Stat(L.T("self.stat.inner"), N(info.Attributes[2]));
                Stat(L.T("self.stat.vitality"), N(info.Attributes[3]));
                Stat(L.T("self.stat.defense"), N(info.Defense));
                Stat(L.T("self.stat.dodge"), N(info.Evasion));
                Stat(L.T("self.stat.crit"), N(info.Crit) + "%");
                ApplyTitle(s, info, _ch.Titles, GameClock.UtcNowMs);
                if (c != null)
                {
                    c.name = info.Character.Name;
                    c.level = info.Character.Level;
                    c.element = info.Character.Element;
                    c.aura = info.Aura;
                    c.hideHat = info.HideHat;
                    c.title = info.Title;
                }
            }
            if (_ch.Skills != null)
            {
                // Cây kỹ năng của hệ, kể cả kỹ năng chưa học (cấp 0) như nguồn giả; nội lực chỉ có khi đã học.
                var skills = new List<OwnedSkill>(_ch.Skills.Count);
                foreach (SkillRow k in _ch.Skills) skills.Add(new OwnedSkill((int)k.Id, k.Level, k.Level >= 1 ? (int)k.Mana : 0));
                s.Skills = skills;
            }
            if (_ch.Capacity > 0)
            {
                s.Items.BagOpen = _ch.Capacity;
                s.Items.Bag.Clear();
                foreach (ItemRow row in _ch.Bag)
                {
                    while (s.Items.Bag.Count < row.Slot) s.Items.Bag.Add(null);
                    s.Items.Bag.Add(WithTerm(Stack(row, _ch.DurabilityOf(DurabilityRow.Bag, row.Slot)), DurabilityRow.Bag, row.Slot));
                }
            }
            Array.Clear(s.Items.Equipped, 0, s.Items.Equipped.Length);
            _wornSlot.Clear();
            foreach (ItemRow row in _ch.Equipment)
            {
                ItemStack it = WithTerm(Stack(row, _ch.DurabilityOf(DurabilityRow.Worn, row.Slot)), DurabilityRow.Worn, row.Slot);
                int kind = WornKind(row, it);
                if (kind < 0 || kind >= s.Items.Equipped.Length) continue;
                s.Items.Equipped[kind] = it;
                _wornSlot[kind] = row.Slot;
            }
            s.Items.BrokenEquip = Array.Exists(s.Items.Equipped, e => e != null && (e.Durability == 0 || e.Term.Ended));
            CostumeState costume = _ch.Costume;
            s.Items.CostumeToggle = costume != null;
            (s.Character.StatsToggle, s.Character.StatsHidden) = (_ch.StatsHidden != null, _ch.StatsHidden == true);
            if (c != null) c.hideCostume = costume != null && costume.Hidden;
            Dress(s, c);
            ApplyFees(s);
            ApplyEffects(s);
        }

        /// <summary>
        /// Sổ danh hiệu khi Online (giao thức 14, game-server/docs/rules/arena.md#danh-hiệu): mỗi dòng của gói Titles là một danh hiệu đã
        /// có, hạn còn lại tính theo giờ máy chủ trong gói (<see cref="TitleBook.LeftMs"/>). Dòng vừa quá hạn mà gói mới của server chưa
        /// tới thì không hiện. Danh hiệu đang đeo lấy theo CharacterInfo: server gửi CharacterInfo trước Titles, hai gói có thể rơi vào
        /// hai khung hình, nên sổ đang mở giữ nguyên các dòng và chỉ đổi dòng đang đeo (danh hiệu vừa dùng thẻ mà gói cũ chưa có thì thêm
        /// một dòng theo CharacterInfo). Chưa có gói (vừa vào game): sổ tạm chỉ có dòng đang đeo của CharacterInfo, hạn theo đồng hồ máy.
        /// </summary>
        public static void ApplyTitle(HudState s, CharacterInfo info, TitleBook book, long nowMs)
        {
            s.Titles.Entries.Clear();
            s.Titles.Worn = -1;
            TitleState.TitleEntry Row(int title, long left) => new TitleState.TitleEntry
            {
                ItemId = title, Group = TitleState.ArenaGroup, Owned = true, ExpiresMs = left,
                Source = L.T(title < TitleState.FirstRemakeTitle ? "titles.source.arena" : "titles.source.card"),
            };
            if (book == null)
            {
                if (info.Title <= 0) return;
                s.Titles.Entries.Add(Row(info.Title, Math.Max(1, info.TitleUntil - nowMs)));
                s.Titles.Worn = info.Title;
                return;
            }
            foreach (TitleRow t in book.Rows)
            {
                long left = book.LeftMs(t.UntilMs, nowMs);
                if (left > 0) s.Titles.Entries.Add(Row(t.Title, left));
            }
            // Đang đeo mà đã quá hạn theo giờ máy chủ (hết hạn giữa trận, CharacterInfo mới chưa về): coi như không đeo.
            long worn = info.Title > 0 ? book.LeftMs(info.TitleUntil, nowMs) : 0;
            if (worn <= 0) return;
            if (!s.Titles.Entries.Exists(e => e.ItemId == info.Title))
            {
                int at = s.Titles.Entries.FindIndex(e => e.ItemId > info.Title);
                s.Titles.Entries.Insert(at < 0 ? s.Titles.Entries.Count : at, Row(info.Title, worn));
            }
            s.Titles.Worn = info.Title;
        }

        public void OpenTitles(HudState s)
        {
            if (_ch.Info != null) ApplyTitle(s, _ch.Info, _ch.Titles, GameClock.UtcNowMs);
            _ch.RequestTitles();
        }

        public string WearTitle(HudState s, int title) => _ch.WearTitle(Math.Max(0, title)) ? "" : Lost;

        /// <summary>Gói Effects mới (đăng nhập, dùng Tăng Kinh Nghiệm) thành danh sách của HUD, chỉ khi gói đổi: ngôi sao x2 dựng
        /// lại với ms của gói như <c>s2c/84</c> → <c>sqir.a(sqho[])</c> của game gốc (docs/app/hud-windows.md#ngôi-sao-x2-exp).</summary>
        void ApplyEffects(HudState s)
        {
            IReadOnlyList<EffectRow> rows = _ch.Effects;
            if (ReferenceEquals(s.Effects.From, rows)) return;
            s.Effects.From = rows;
            var list = new List<EffectState.TimedEffect>(rows.Count);
            foreach (EffectRow e in rows)
                list.Add(new EffectState.TimedEffect { Kind = e.Kind, MsLeft = e.MsLeft > long.MaxValue ? long.MaxValue : (long)e.MsLeft });
            s.Effects.Set(list);
        }

        /// <summary>Ô của bảng nhân vật (<c>HudState.Items.Equipped</c>) cho món đang mặc <paramref name="row"/>; −1 khi không biết.</summary>
        internal static int WornKind(ItemRow row, ItemStack it)
        {
            ItemDef d = Cat?.Get(it.ItemId);
            int kind = d != null ? ItemCatalog.EquipKind(d.type) : -1;
            if (kind < 0 && row.Slot >= 0 && row.Slot < ClientKind.Length) kind = ClientKind[row.Slot];
            return kind;
        }

        /// <summary>Thêm hạn dùng của gói Costume cho cải trang; món khác giữ nguyên.</summary>
        ItemStack WithTerm(ItemStack it, int place, int slot)
        {
            if (Cat?.Get(it.ItemId)?.type == CostumeSpec.ItemType) it.Term = _ch.TermOf(place, slot);
            return it;
        }

        /// <summary>Tên server gửi của cải trang có hạn ("Ninja Ảnh Sát (7 ngày)", thư và chợ); "" khi trùng bảng vật phẩm.</summary>
        static string NamedTerm(ItemDef d, string name) =>
            d != null && d.type == CostumeSpec.ItemType && name != null && name != d.name && name.StartsWith(d.name, StringComparison.Ordinal) ? name : "";

        internal static ItemStack Stack(ItemRow row, DurabilityRow? durability)
        {
            int id = ServerItemIds.ClientItemId(row.ItemId);
            ItemDef d = Cat?.Get(id);
            if (Cat != null) // món bảng của game không có: đồ mẫu của server, hay món lạ hiện bằng tên server gửi
                d = d == null && ServerTemplate(id, row.Name) is ItemDef t ? Cat.Remember(t) : Cat.Remember(id, row.Name, row.Quantity > 1);
            return new ItemStack
            {
                ItemId = id,
                Quantity = Math.Max(1, row.Quantity),
                Locked = row.Locked,
                Plus = row.Plus,
                Element = row.Element,
                Quality = d != null && d.IsEquipment ? row.Quality : Quality.None,
                Durability = durability.HasValue ? (int)durability.Value.Current : -1,
                MaxDurability = durability.HasValue ? (int)durability.Value.Max : 0,
                Named = NamedTerm(d, row.Name),
                // Chỉ số món đi kèm bản ghi như game gốc (mã it0, tổng đã cộng cường hoá): xem chi tiết không cần hỏi server.
                Stats = row.Stats != null ? new List<KeyValuePair<int, int>>(row.Stats) : new List<KeyValuePair<int, int>>(),
                // Lỗ, sao, đá đã khảm đi theo món (giao thức 21, docs/remake/bao-thach-impl.md mục 4).
                Holes = row.Holes,
                Stars = row.Stars,
                Gems = row.Gems != null ? new List<GemSocket>(row.Gems) : new List<GemSocket>(),
            };
        }

        /// <summary>Hình trên người theo đồ đang mặc (như <c>MockWorld.Dress</c>).</summary>
        static void Dress(HudState s, CharacterRecord c)
        {
            if (c == null) return;
            int Sheet(int kind) => s.Items.Equipped[kind] is ItemStack it && Cat?.Get(it.ItemId) is ItemDef d && d.graphic > 0 ? d.graphic : 0;
            c.hat = Sheet(0);
            c.clothing = Sheet(1);
            c.weapon = Sheet(4);
            c.weaponLevel = s.Items.Equipped[4]?.Plus ?? 0;
            c.weaponElement = s.Items.Equipped[4]?.Element ?? 0;
            if (Cat == null) return;
            WornLook.ApplyWing(s.Items.Equipped, Cat, c);
            c.pet = WornLook.Pet(s.Items.Equipped, Cat);
            WornLook.ApplyCostume(s.Items.Equipped, Cat, c);
        }

        static string Sent(bool ok) => ok ? "" : Lost;

        public string Equip(HudState s, CharacterRecord c, int slot) => Sent(_ch.Equip(slot));

        public string Unequip(HudState s, CharacterRecord c, int kind) => _wornSlot.TryGetValue(kind, out int slot) ? Sent(_ch.Unequip(slot)) : "";

        public string Repair(HudState s, int kind) =>
            _wornSlot.TryGetValue(kind, out int slot) ? Sent(_ch.Repair(DurabilityRow.Worn, slot)) : "";

        public string RepairBag(HudState s, int slot) => Sent(_ch.Repair(DurabilityRow.Bag, slot));

        /// <summary>
        /// Hỏi server thưởng đúng hệ, bộ cùng hệ của món đang mặc ở ô <paramref name="kind"/> (client), ở ô túi <paramref name="bagSlot"/>
        /// hay ở ô Kho đồ <paramref name="stashSlot"/> (game-server/docs/rules/items.md#thưởng-đúng-hệ-và-bộ-cùng-hệ); trả lời về
        /// <see cref="BonusArrived"/> với (nơi, ô) của server. False khi không gửi được hay không biết ô.
        /// </summary>
        public bool AskBonus(int kind, int bagSlot, int stashSlot, out int place, out int slot)
        {
            place = kind >= 0 ? DurabilityRow.Worn : bagSlot >= 0 ? DurabilityRow.Bag : DurabilityRow.Stash;
            slot = bagSlot >= 0 ? bagSlot : stashSlot;
            if (kind >= 0 && !_wornSlot.TryGetValue(kind, out slot)) return false;
            return slot >= 0 && _ch.ItemDetail(place, slot);
        }

        /// <summary>GearBonus của server (trả lời <see cref="AskBonus"/>).</summary>
        public event Action<GearBonusRow> BonusArrived
        {
            add => _ch.BonusArrived += value;
            remove => _ch.BonusArrived -= value;
        }

        public string Use(HudState s, int slot) => Sent(_ch.UseItem(slot));
        public string UseMany(HudState s, int slot, int count) => Sent(_ch.UseMany(slot, count));
        public bool CanUseMany => _ch.CanUseMany;

        public string Drop(HudState s, int slot) => Sent(_ch.Drop(slot));

        /// <summary>Phúc lợi của server (bước 6); null thì giữ dữ liệu của nguồn giả (test, bản build cũ).</summary>
        public RemoteWelfare Welfare { get; set; }

        /// <summary>Thẻ sứ quân của người chơi khác (ClanTags); null: không vẽ thẻ.</summary>
        public IClanService Clan { get; set; }

        /// <summary>Đổ bảng và chấm đỏ Phúc lợi mới nhất của server vào <paramref name="s"/> (<see cref="WelfareView"/>).</summary>
        public void ApplyWelfare(HudState s)
        {
            if (Welfare != null) WelfareView.Apply(s, Welfare.Info, Welfare.Dots);
        }

        /// <summary>Như <see cref="ApplyWelfare(HudState)"/>: bản của server mà nguồn giữ, bỏ qua <paramref name="info"/>, <paramref name="dots"/>.</summary>
        public void ApplyWelfare(HudState s, WelfareInfo info, int dots) => ApplyWelfare(s);

        RemoteOpen _opener;
        HudState _feeState;

        /// <summary>Đập trứng, mở rương trên server (bước 6); null thì nút Mở báo "Chưa nối máy chủ". Bảng phí tới sau
        /// <see cref="Fill"/> thì đổ ngay vào HudState đã đổ gần nhất (bảng chỉ đọc lúc bấm Mở).</summary>
        public RemoteOpen Opener
        {
            get => _opener;
            set
            {
                if (_opener != null)
                {
                    _opener.FeesChanged -= OnFees;
                    _opener.ChoosersChanged -= OnFees;
                }
                _opener = value;
                if (_opener == null) return;
                _opener.FeesChanged += OnFees;
                _opener.ChoosersChanged += OnFees;
            }
        }

        void OnFees()
        {
            if (_feeState != null) ApplyFees(_feeState);
        }

        /// <summary>Gửi OpenItem (nhiều món: thêm số món); kết quả về bằng Notice, CharacterInfo, BagSlots (<see cref="RemoteOpen"/>).</summary>
        public string Open(HudState s, int slot, int count = 1) => Opener == null ? NotConnected : Sent(Opener.Open(slot, count));

        public string Choose(HudState s, int slot, int box, int kind) =>
            Opener == null ? NotConnected : Sent(Opener.Choose(slot, ServerItemIds.ServerItemId(box), Array.IndexOf(ClientKind, kind)));

        public string Pick(HudState s, int slot, int box, int item) =>
            Opener == null ? NotConnected : Sent(Opener.Pick(slot, ServerItemIds.ServerItemId(box), ServerItemIds.ServerItemId(item)));

        /// <summary>Đã gửi OpenItem, server chưa trả lời: cửa sổ vật phẩm giữ hộp chờ (docs/remake/client-server-plan.md, bước 6).</summary>
        public bool OpenWaiting => Opener != null && Opener.Waiting;

        /// <summary>
        /// Bảng phí, các hộp chọn loại đồ và hộp chọn món của server vào <see cref="ItemState.OpenFees"/>, <see cref="ItemState.Choosers"/>,
        /// <see cref="ItemState.Pickers"/> theo mã món của client; loại tiền giữ mã của server
        /// (0 Xu, 2 Kim). Phí Kim <see cref="ItemSlotRules.OpenCheck"/> coi là không hỏi, server tự kiểm.
        /// </summary>
        void ApplyFees(HudState s)
        {
            _feeState = s;
            if (Opener?.Choosers is IReadOnlyList<OpenChooserRow> choosers)
            {
                s.Items.Choosers.Clear();
                foreach (OpenChooserRow box in choosers)
                    s.Items.Choosers[ServerItemIds.ClientItemId(box.Box)] = box.Kinds.Where(k => k < ClientKind.Length).Select(k => ClientKind[k]).ToArray();
            }
            if (Opener?.Pickers is IReadOnlyList<OpenPickerRow> pickers)
            {
                s.Items.Pickers.Clear();
                foreach (OpenPickerRow box in pickers)
                    s.Items.Pickers[ServerItemIds.ClientItemId(box.Box)] = box.Gifts
                        .Select(g => new ItemState.PickGift { Item = ServerItemIds.ClientItemId(g.Item), Min = g.Min, Max = g.Max, Days = g.Days })
                        .ToArray();
            }
            IReadOnlyList<OpenFeeRow> fees = Opener?.Fees;
            if (fees == null) return;
            s.Items.OpenFees.Clear();
            foreach (OpenFeeRow f in fees)
                s.Items.OpenFees[ServerItemIds.ClientItemId(f.Item)] = new ItemState.OpenFee { Fee = (int)Math.Min(f.Fee, int.MaxValue), Currency = f.Currency };
        }

        public void Sort(HudState s) => _ch.Sort();

        public string AddPoints(HudState s, int stat, int amount)
        {
            if (stat < 0 || stat >= ServerAttribute.Length || amount < 1) return "";
            if (s.Character.Potential < amount) return AttributeSpec.NoPoints;
            return Sent(_ch.AddPoints(ServerAttribute[stat], amount));
        }

        // Mở vật phẩm, thư, chợ: bước 6. Không gọi nguồn giả ở đây vì nó sửa túi đồ trên máy, lệch với túi của server.
        public string ClaimMail(HudState s, MailState.Mail m) => NotConnected;
        public string Sell(HudState s, int slot, int quantity, long price, int currency) => NotConnected;

        /// <summary>Mỗi gói LearnSkill lên một cấp; server kiểm hệ, kỹ năng trước, cấp nhân vật, điểm, rồi trả Skills và
        /// CharacterInfo (không được thì Notice).</summary>
        public void OpenedPanel(int panel) => _ch.OpenPanel(panel);

        public void HideHat(CharacterRecord c)
        {
            if (c != null && !_ch.HideHat(c.hideHat)) c.hideHat = !c.hideHat;
        }

        public string EndExpLock(HudState s) => _ch.EndEffect(Games.UI.Specs.HudEffectSpec.ExpLockKind) ? "" : Lost;

        public void HideCostume(HudState s, CharacterRecord c)
        {
            if (c == null) return;
            if (!_ch.HideCostume(c.hideCostume)) c.hideCostume = !c.hideCostume;
            WornLook.ApplyCostume(s.Items.Equipped, Cat, c);
        }

        public void HideStats(HudState s, bool hide)
        {
            if (_ch.HideStats(hide)) s.Character.StatsHidden = hide;
        }

        public string UpgradeSkill(HudState s, int skill, int amount)
        {
            bool ok = true;
            for (int i = 0; i < amount && ok; i++) ok = _ch.LearnSkill(skill);
            return Sent(ok);
        }

        /// <summary>Phần bản đồ của server (đổi bản đồ, Bản đồ thế giới); null thì Vào thành dùng nguồn giả (test, bản build cũ).</summary>
        public RemoteWorld World { get; set; }

        /// <summary>
        /// Vào thành trên Bản đồ thế giới (docs/app/map-travel.md): gửi EnterRegion (như c2s/13 ("M99", dòng) của game gốc) rồi trả "".
        /// Server kiểm khoá (cấp, nhiệm vụ, chưa mở) và đưa nhân vật tới chỗ đến của bản đồ đó bằng gói Map; không được thì Notice
        /// với lời của game gốc. Màn bản đồ hiện hộp chờ "Vui lòng chờ..." như khi qua cổng (<see cref="RemoteWorld.RegionRequested"/>).
        /// </summary>
        public string EnterRegion(HudState s, int region)
        {
            if (World == null) return _mock?.EnterRegion(s, region) ?? NotConnected;
            return Sent(World.EnterRegion(Games.UI.Screens.WorldMapRules.RowOf(region)));
        }

        public IPlayerFeed Players(MapData map) => _players != null ? new RemotePlayerFeed(_players, map.id, Clan) : _mock?.Players(map);
    }
}
