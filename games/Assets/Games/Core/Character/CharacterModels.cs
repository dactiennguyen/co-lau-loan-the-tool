using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Items;

namespace Games.Core.Character
{
    /// <summary>Một dòng của gói Titles: danh hiệu đã có (mã vật phẩm danh hiệu) và hạn theo giờ máy chủ (ms Unix).</summary>
    public sealed class TitleRow
    {
        public int Title;
        public long UntilMs;
    }

    /// <summary>
    /// Gói Titles (S2C 243): Sổ danh hiệu của nhân vật. Server chỉ gửi danh hiệu đã có còn hạn; nhóm (tab) và "Cách lấy" do client đặt
    /// (game-server/docs/rules/arena.md#danh-hiệu).
    /// </summary>
    public sealed class TitleBook
    {
        /// <summary>Giờ máy chủ lúc gửi (ms Unix).</summary>
        public long ServerNowMs;
        /// <summary>Danh hiệu đang đeo; 0 = không đeo.</summary>
        public int Worn;
        public List<TitleRow> Rows = new List<TitleRow>();
        /// <summary>Giờ máy lúc nhận gói: hạn còn lại đếm tiếp từ đây, không phụ thuộc đồng hồ máy đúng hay sai.</summary>
        public long ReceivedMs;

        /// <summary>Ms còn lại của hạn <paramref name="untilMs"/> lúc đồng hồ máy chỉ <paramref name="nowMs"/>: so với giờ máy chủ trong gói
        /// cộng thời gian đã trôi trên máy từ lúc nhận.</summary>
        public long LeftMs(long untilMs, long nowMs) => untilMs - (ServerNowMs + Math.Max(0, nowMs - ReceivedMs));
    }

    /// <summary>Gói CharacterInfo (S2C 8): khối nhân vật rồi chỉ số. Thứ tự tiềm năng: Cường Lực, Thân Pháp, Nội Lực, Thể Lực.</summary>
    public sealed class CharacterInfo
    {
        public CharacterBlock Character = new CharacterBlock();
        public ulong Exp, ExpNext;
        public uint Hp, MaxHp;
        public ulong Xu;
        public int Map, X, Y;
        public uint Potential;
        public int[] Allocated = new int[4];
        public uint SkillPoints;
        public uint[] Attributes = new uint[4];
        public uint Attack, Defense, Accuracy, Evasion, Crit;
        public ulong Kim;
        /// <summary>Loại hào quang 0–4 theo cấp cường hoá đồ đang mặc.</summary>
        public int Aura;
        public bool HideHat;
        /// <summary>Danh vọng; danh hiệu còn hạn (mã vật phẩm, 0 = không có) và hạn ms Unix (giao thức 13,
        /// game-server/docs/rules/arena.md#danh-hiệu).</summary>
        public uint Fame;
        public int Title;
        public long TitleUntil;
        /// <summary>Thanh vàng (giao thức 15): điểm đang có và mức đầy đang áp dụng (&gt; 0). Server tự đổi thưởng khi đầy; điểm chỉ
        /// lớn hơn mức đầy khi server chưa đổi được (ví tiền đã chạm trần).</summary>
        public ulong GoldBar, GoldBarCap;
    }

    /// <summary>Một ô túi hay một món đang mặc (Bag, BagSlots, Equipment): mã, tên, số lượng và thuộc tính món.</summary>
    public sealed class ItemRow
    {
        /// <summary>Ô túi (0..sức chứa − 1), hay ô trang bị (0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền, 6 thú cưng, 7 cánh).</summary>
        public int Slot;
        public uint ItemId;
        public string Name = "";
        public int Quantity = 1;
        public bool Locked;
        public int Plus;
        /// <summary>1 Hỏa, 2 Lôi, 4 Thủy, 0 không.</summary>
        public int Element;
        public Quality Quality;
        /// <summary>Chỉ số món: (mã chỉ số theo bảng <c>it0</c>, tổng đã cộng cường hoá), như <see cref="ItemStack.Stats"/>.</summary>
        public List<KeyValuePair<int, int>> Stats = new List<KeyValuePair<int, int>>();
        /// <summary>Đuôi đá (giao thức 21, <see cref="ItemGemTail"/>): số lỗ, số sao, đá theo lỗ, như <see cref="ItemStack.Holes"/>.</summary>
        public int Holes, Stars;
        public List<GemSocket> Gems = new List<GemSocket>();
    }

    /// <summary>Độ bền một món (gói Durability): nơi 0 đang mặc, 1 túi, 2 Kho đồ (gói Durability không có, chỉ ItemDetail dùng).</summary>
    public readonly struct DurabilityRow
    {
        public const int Worn = 0, Bag = 1, Stash = 2;
        public readonly int Place, Slot;
        public readonly uint Current, Max;

        public DurabilityRow(int place, int slot, uint current, uint max)
        {
            Place = place;
            Slot = slot;
            Current = current;
            Max = max;
        }
    }

    /// <summary>Gói Costume: Ẩn Cải Trang và hạn của từng món có hạn (nơi, ô như <see cref="DurabilityRow"/>).</summary>
    public sealed class CostumeState
    {
        public bool Hidden;
        public List<CostumeRow> Rows = new List<CostumeRow>();
    }

    public readonly struct CostumeRow
    {
        public readonly int Place, Slot;
        public readonly CostumeTerm Term;

        public CostumeRow(int place, int slot, CostumeTerm term)
        {
            Place = place;
            Slot = slot;
            Term = term;
        }
    }

    /// <summary>Hiệu ứng có hạn giờ (gói Effects): loại (1 x2 EXP, 2 khoá EXP), phần trăm, ms còn lại.</summary>
    public readonly struct EffectRow
    {
        public readonly int Kind, Percent;
        public readonly ulong MsLeft;

        public EffectRow(int kind, int percent, ulong msLeft)
        {
            Kind = kind;
            Percent = percent;
            MsLeft = msLeft;
        }
    }

    /// <summary>Một kỹ năng của hệ nhân vật (gói Skills): cấp đã học (0 chưa học) và cái cần để lên cấp sau.</summary>
    public sealed class SkillRow
    {
        public uint Id;
        public string Name = "";
        /// <summary>Kỹ năng phải học trước; 0 không cần.</summary>
        public uint Requires;
        public int Level, MaxLevel;
        /// <summary>Cấp nhân vật và điểm kỹ năng cần cho cấp sau; 0 khi đã tối đa.</summary>
        public int NextLevel, NextPoints;
        /// <summary>Nội lực, sát thương ở cấp đang có (cấp 1 khi chưa học).</summary>
        public uint Mana, Damage;
        public bool Usable;
        public string Text = "", NextText = "";
    }
}
