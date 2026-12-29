using System;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Welfare;
using Games.UI.Screens;

namespace Games
{
    public interface IWorldDataSource
    {
        void Seed(HudState s);
        void Fill(HudState s, CharacterRecord c);
        /// <summary>
        /// Gói nhân vật/túi đồ của server vừa tới: đổ bản mới nhất vào <paramref name="s"/> và <paramref name="c"/>, true khi đã đổ (HUD vẽ
        /// lại). Offline không có gói nên không làm gì, trả false.
        /// </summary>
        bool ApplyCharacter(HudState s, CharacterRecord c);
        /// <summary>
        /// Phúc lợi vừa đổi: đổ bảng và chấm đỏ vào <paramref name="s"/>. Online: bản của server mà nguồn giữ (không dùng hai tham số sau);
        /// Offline: <paramref name="info"/>, <paramref name="dots"/> của dịch vụ màn bản đồ đang nghe (<see cref="WelfareView.Apply"/>).
        /// </summary>
        void ApplyWelfare(HudState s, WelfareInfo info, int dots);
        string Equip(HudState s, CharacterRecord c, int slot);
        string Unequip(HudState s, CharacterRecord c, int kind);
        string Repair(HudState s, int kind);
        string RepairBag(HudState s, int slot);
        /// <summary>Mở <paramref name="count"/> món cùng loại với món ở ô <paramref name="slot"/> (trứng, rương; 1 là như game gốc).</summary>
        string Open(HudState s, int slot, int count = 1);
        /// <summary>Đã gửi mở món (<see cref="Open"/>), chưa có trả lời: cửa sổ vật phẩm giữ hộp chờ. Offline luôn false (trả lời ngay).</summary>
        bool OpenWaiting { get; }
        /// <summary>Mở hộp chọn loại đồ (<see cref="ItemState.Choosers"/>) ở ô <paramref name="slot"/>, nhận một món ngẫu nhiên của ô trang bị
        /// <paramref name="kind"/>; chờ như <see cref="Open"/>.</summary>
        string Choose(HudState s, int slot, int box, int kind);
        /// <summary>Mở hộp chọn món (<see cref="ItemState.Pickers"/>) ở ô <paramref name="slot"/>, nhận món <paramref name="item"/>; chờ như <see cref="Open"/>.</summary>
        string Pick(HudState s, int slot, int box, int item);
        /// <summary>
        /// Hỏi thưởng đúng hệ, bộ cùng hệ của món đang mặc ở ô <paramref name="kind"/>, ở ô túi <paramref name="bagSlot"/> hay ở ô Kho đồ
        /// <paramref name="stashSlot"/> (−1: không phải nơi đó); trả lời về <see cref="BonusArrived"/> với (<paramref name="place"/>, <paramref name="slot"/>). False khi không hỏi (Offline: bảng chi
        /// tiết tự tính, không hỏi).
        /// </summary>
        bool AskBonus(int kind, int bagSlot, int stashSlot, out int place, out int slot);
        /// <summary>Trả lời của <see cref="AskBonus"/>.</summary>
        event Action<GearBonusRow> BonusArrived;
        string Use(HudState s, int slot);
        /// <summary>Dùng <paramref name="count"/> món của chồng ở ô <paramref name="slot"/> một lần (<see cref="ItemSlotRules.UsesMany"/>).</summary>
        string UseMany(HudState s, int slot, int count);
        /// <summary>Server nhận <see cref="UseMany"/>; false thì Sử dụng dùng từng cái như cũ.</summary>
        bool CanUseMany { get; }
        string Drop(HudState s, int slot);
        void Sort(HudState s);
        string ClaimMail(HudState s, MailState.Mail m);
        string EnterRegion(HudState s, int region);
        string AddPoints(HudState s, int stat, int amount);
        string UpgradeSkill(HudState s, int skill, int amount);
        /// <summary>Người chơi vừa mở một bảng (<see cref="Games.Core.Quest.Panels"/>), cho Nhiệm vụ tân thủ. Không trả lời.</summary>
        void OpenedPanel(int panel);
        /// <summary>Ô Ẩn Nón của Bản thân vừa đổi (<see cref="CharacterRecord.hideHat"/> đã đổi trên máy).</summary>
        void HideHat(CharacterRecord c);
        /// <summary>Ô Ẩn Cải Trang của Bản thân vừa đổi (<see cref="CharacterRecord.hideCostume"/> đã đổi trên máy): gửi server, vẽ lại
        /// <see cref="CharacterRecord.costume"/>.</summary>
        void HideCostume(HudState s, CharacterRecord c);
        /// <summary>Bấm ô Ẩn Chỉ Số của Bản thân: đổi <c>HudState.Character.StatsHidden</c> thành <paramref name="hide"/> và gửi
        /// server; không gửi được thì giữ như cũ.</summary>
        void HideStats(HudState s, bool hide);
        /// <summary>Gỡ sớm khoá EXP của Ẩn Binh Phù. Online gửi server, ngôi sao mất khi gói Effects về; Offline bỏ ngay. Trả lời báo
        /// lỗi, rỗng khi không có.</summary>
        string EndExpLock(HudState s);
        /// <summary>Đăng bán lên Chợ trời; <paramref name="currency"/> là tiền của giá (<see cref="Games.Core.Market.MarketCurrency"/>).</summary>
        string Sell(HudState s, int slot, int quantity, long price, int currency);
        /// <summary>Sổ danh hiệu sắp mở: Online tính lại hạn còn lại theo giờ máy chủ và xin sổ mới (gói về thì HUD vẽ lại);
        /// Offline không làm gì.</summary>
        void OpenTitles(HudState s);
        /// <summary>Đeo danh hiệu <paramref name="title"/> (mã vật phẩm) của sổ, hay Tháo khi <paramref name="title"/> ≤ 0. Online gửi
        /// server, sổ đổi khi gói về; Offline đổi ngay. Trả lời báo lỗi, rỗng khi không có.</summary>
        string WearTitle(HudState s, int title);
        IPlayerFeed Players(MapData map);
    }
}
