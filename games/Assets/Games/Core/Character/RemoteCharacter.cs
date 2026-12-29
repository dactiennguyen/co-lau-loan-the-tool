using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Smith;

namespace Games.Core.Character
{
    /// <summary>
    /// Nhân vật và túi đồ của chế độ Online (bước 3 của docs/remake/client-server-plan.md): giữ bản mới nhất của
    /// CharacterInfo, Bag (cộng các BagSlots sau đó), Equipment, Durability, Effects, Skills; gửi Equip, Unequip, UseItem, AddPoints, LearnSkill,
    /// Repair, DropItem, SortBag. Server trả kết quả bằng chính các gói trên (và Notice khi không được), nên các lệnh
    /// không chờ trả lời. Đăng ký gói ngay khi dựng (trước EnterGame). <see cref="Changed"/> chạy trên luồng gọi Pump.
    /// </summary>
    public sealed class RemoteCharacter
    {
        readonly Func<int, byte[], bool> _send;
        readonly SortedDictionary<int, ItemRow> _bag = new SortedDictionary<int, ItemRow>();

        public RemoteCharacter(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        public RemoteCharacter(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.CharacterInfo, f =>
            {
                Info = CharacterMessages.Info(f.Payload);
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.SelfId, f =>
            {
                SelfId = CharacterMessages.SelfId(f.Payload);
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.Bag, f =>
            {
                (int cap, List<ItemRow> items) = CharacterMessages.Bag(f.Payload);
                Capacity = cap;
                _bag.Clear();
                foreach (ItemRow it in items) _bag[it.Slot] = it;
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.BagSlots, f =>
            {
                foreach ((int slot, ItemRow? it) in CharacterMessages.BagSlots(f.Payload))
                {
                    if (it != null) _bag[slot] = it;
                    else _bag.Remove(slot);
                }
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.Equipment, f =>
            {
                Equipment = CharacterMessages.Equipment(f.Payload);
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.Durability, f =>
            {
                Durability = CharacterMessages.Durability(f.Payload);
                Arrived = true;
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.Costume, f =>
            {
                Costume = CharacterMessages.Costume(f.Payload);
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.SmithFeatures, f => CanUseMany = (SmithMessages.Features(f.Payload) & SmithMessages.FeatureUseMany) != 0);
            r.On(Opcodes.S2C.StatsHidden, f =>
            {
                // Gói của người đang xem (trước PlayerInfo) cũng tới đây: chỉ lấy gói của mình, server gửi SelfId trước.
                (ulong id, bool hidden) = CharacterMessages.StatsHidden(f.Payload);
                if (!CharacterMessages.IsSelf(id, SelfId)) return;
                StatsHidden = hidden;
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.Effects, f =>
            {
                Effects = CharacterMessages.Effects(f.Payload);
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.Skills, f =>
            {
                Skills = CharacterMessages.Skills(f.Payload);
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.GearBonus, f => BonusArrived?.Invoke(CharacterMessages.GearBonus(f.Payload)));
            r.On(Opcodes.S2C.Titles, f =>
            {
                Titles = CharacterMessages.Titles(f.Payload, Now());
                Changed?.Invoke();
            });
        }

        /// <summary>Đồng hồ máy (ms Unix), ghi giờ nhận gói Titles.</summary>
        public Func<long> Now = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        /// <summary>Sổ danh hiệu gần nhất (gói Titles); null khi chưa nhận trong phiên này.</summary>
        public TitleBook? Titles { get; private set; }

        /// <summary>ID nhân vật trong game (gói SelfId); 0 khi chưa nhận (server cũ không gửi).</summary>
        public ulong SelfId { get; private set; }

        /// <summary>CharacterInfo gần nhất; null khi chưa vào game.</summary>
        public CharacterInfo? Info { get; private set; }

        /// <summary>Sức chứa túi (42 + ô Túi vải); 0 khi chưa nhận Bag.</summary>
        public int Capacity { get; private set; }

        /// <summary>Các ô túi có đồ, theo thứ tự ô.</summary>
        public IEnumerable<ItemRow> Bag => _bag.Values;

        public int BagCount => _bag.Count;

        public ItemRow? BagAt(int slot) => _bag.TryGetValue(slot, out ItemRow it) ? it : null;

        public IReadOnlyList<ItemRow> Equipment { get; private set; } = Array.Empty<ItemRow>();
        public IReadOnlyList<DurabilityRow> Durability { get; private set; } = Array.Empty<DurabilityRow>();

        /// <summary>Đã nhận đủ túi, đồ đang mặc và độ bền của lần vào game này (server gửi độ bền sau cùng).</summary>
        public bool Arrived { get; private set; }
        public IReadOnlyList<EffectRow> Effects { get; private set; } = Array.Empty<EffectRow>();

        /// <summary>Gói Costume gần nhất; null khi phiên này chưa có (không có cải trang, server cũ): không hiện ô Ẩn Cải Trang.</summary>
        public CostumeState? Costume { get; private set; }

        /// <summary>Mình đang Ẩn Chỉ Số (gói StatsHidden); null khi phiên này chưa nhận (server cũ): không hiện ô Ẩn Chỉ Số.</summary>
        public bool? StatsHidden { get; private set; }

        /// <summary>Kỹ năng của hệ nhân vật (gói Skills); null khi chưa nhận.</summary>
        public IReadOnlyList<SkillRow>? Skills { get; private set; }

        /// <summary>Một gói nhân vật hay túi đồ vừa tới.</summary>
        public event Action? Changed;

        /// <summary>GearBonus trả lời <see cref="ItemDetail"/>.</summary>
        public event Action<GearBonusRow>? BonusArrived;

        /// <summary>Đăng xuất, mất kết nối: quên nhân vật cũ.</summary>
        public void Reset()
        {
            Info = null;
            SelfId = 0;
            Capacity = 0;
            _bag.Clear();
            Equipment = Array.Empty<ItemRow>();
            Durability = Array.Empty<DurabilityRow>();
            Arrived = false;
            Costume = null;
            StatsHidden = null;
            CanUseMany = false;
            Effects = Array.Empty<EffectRow>();
            Skills = null;
            Titles = null;
        }

        /// <summary>Độ bền hiện tại của món ở (nơi, ô); null khi món không có độ bền.</summary>
        public DurabilityRow? DurabilityOf(int place, int slot)
        {
            foreach (DurabilityRow d in Durability)
                if (d.Place == place && d.Slot == slot) return d;
            return null;
        }

        /// <summary>Hạn dùng của món ở (nơi, ô). Gói Costume có thể cũ hơn túi (server không gửi khi hết cải trang): nơi gọi chỉ dùng
        /// cho món loại cải trang.</summary>
        public CostumeTerm TermOf(int place, int slot)
        {
            if (Costume != null)
                foreach (CostumeRow row in Costume.Rows)
                    if (row.Place == place && row.Slot == slot) return row.Term;
            return default;
        }

        public bool Equip(int bagSlot) => _send(Opcodes.C2S.Equip, CharacterMessages.Equip(bagSlot));
        public bool Unequip(int equipSlot) => _send(Opcodes.C2S.Unequip, CharacterMessages.Unequip(equipSlot));
        public bool UseItem(int bagSlot) => _send(Opcodes.C2S.UseItem, CharacterMessages.UseItem(bagSlot));
        /// <summary>Server nhận UseMany (cờ <see cref="SmithMessages.FeatureUseMany"/> lúc vào thế giới); false thì Sử dụng dùng từng cái.</summary>
        public bool CanUseMany { get; private set; }

        /// <summary>Dùng nhiều; không gửi khi server chưa báo <see cref="CanUseMany"/> (server cũ đóng kết nối khi gặp gói lạ).</summary>
        public bool UseMany(int bagSlot, int count) => CanUseMany && _send(Opcodes.C2S.UseMany, CharacterMessages.UseMany(bagSlot, count));
        public bool Drop(int bagSlot) => _send(Opcodes.C2S.DropItem, CharacterMessages.DropItem(bagSlot));
        public bool Sort() => _send(Opcodes.C2S.SortBag, Array.Empty<byte>());
        public bool AddPoints(int stat, int amount) => _send(Opcodes.C2S.AddPoints, CharacterMessages.AddPoints(stat, amount));
        public bool LearnSkill(int skill) => _send(Opcodes.C2S.LearnSkill, CharacterMessages.LearnSkill(skill));
        public bool OpenPanel(int panel) => _send(Opcodes.C2S.OpenPanel, CharacterMessages.OpenPanel(panel));
        public bool HideHat(bool hide) => _send(Opcodes.C2S.HideHat, CharacterMessages.HideHat(hide));
        /// <summary>Gỡ sớm hiệu ứng <paramref name="kind"/>; kết quả về bằng Notice và Effects.</summary>
        public bool EndEffect(int kind) => _send(Opcodes.C2S.EndEffect, CharacterMessages.EndEffect(kind));
        /// <summary>Ẩn Cải Trang; không gửi khi phiên này chưa nhận gói Costume (server cũ không biết gói này).</summary>
        public bool HideCostume(bool hide) => Costume != null && _send(Opcodes.C2S.HideCostume, CharacterMessages.HideCostume(hide));
        /// <summary>Ẩn Chỉ Số; không gửi khi phiên này chưa nhận gói StatsHidden (server cũ không biết gói này). Trả lời là StatsHidden.</summary>
        public bool HideStats(bool hide) => StatsHidden != null && _send(Opcodes.C2S.HideStats, CharacterMessages.HideStats(hide));
        /// <summary>Xin Sổ danh hiệu; trả lời là gói Titles (<see cref="Titles"/>, <see cref="Changed"/>).</summary>
        public bool RequestTitles() => _send(Opcodes.C2S.Titles, Array.Empty<byte>());
        /// <summary>Đeo danh hiệu <paramref name="title"/> của sổ; 0 = Tháo. Kết quả về bằng Notice, CharacterInfo, Titles.</summary>
        public bool WearTitle(int title) => _send(Opcodes.C2S.TitleWear, CharacterMessages.TitleWear(title));
        public bool Repair(int place, int slot) => _send(Opcodes.C2S.Repair, CharacterMessages.Repair(place, slot));

        /// <summary>Hỏi chỉ số và thưởng đúng hệ, bộ cùng hệ của món ở (nơi, ô); trả lời về <see cref="BonusArrived"/>.</summary>
        public bool ItemDetail(int place, int slot) => _send(Opcodes.C2S.ItemDetail, CharacterMessages.ItemDetail(place, slot));
    }
}
