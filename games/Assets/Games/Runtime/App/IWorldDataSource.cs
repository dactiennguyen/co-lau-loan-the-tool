using Games.Core.Common;
using Games.Core.Map;
using Games.UI.Screens;

namespace Games
{
    public interface IWorldDataSource
    {
        void Seed(HudState s);
        void Fill(HudState s, CharacterRecord c);
        string Equip(HudState s, CharacterRecord c, int slot);
        string Unequip(HudState s, CharacterRecord c, int kind);
        string Repair(HudState s, int kind);
        string RepairBag(HudState s, int slot);
        string Open(HudState s, int slot);
        string Use(HudState s, int slot);
        string Drop(HudState s, int slot);
        void Sort(HudState s);
        string ClaimMail(HudState s, HudState.Mail m);
        string EnterRegion(HudState s, int region);
        string AddPoints(HudState s, int stat, int amount);
        string UpgradeSkill(HudState s, int skill, int amount);
        /// <summary>Người chơi vừa mở một bảng (<see cref="Games.Core.Quest.Panels"/>), cho Nhiệm vụ tân thủ. Không trả lời.</summary>
        void OpenedPanel(int panel);
        /// <summary>Ô Ẩn Nón của Bản thân vừa đổi (<see cref="CharacterRecord.hideHat"/> đã đổi trên máy).</summary>
        void HideHat(CharacterRecord c);
        string Sell(HudState s, int slot, int quantity, long price);
        IPlayerFeed Players(MapData map);
    }
}
