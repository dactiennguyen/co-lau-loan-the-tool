using System;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Welfare;
using Games.UI.Screens;
using UnityEngine;

namespace Games.Dev
{
    sealed class MockWorldSource : IWorldDataSource
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => OfflineMocks.Registered.World = new MockWorldSource();

        public void Seed(HudState s) => MockDefaults.Seed(s);
        public void Fill(HudState s, CharacterRecord c)
        {
            MockWorld.Fill(s, c);
            MockSkills.Fill(s, c);
        }
        /// <summary>Không có gói của server.</summary>
        public bool ApplyCharacter(HudState s, CharacterRecord c) => false;
        public void ApplyWelfare(HudState s, WelfareInfo info, int dots) => WelfareView.Apply(s, info, dots);
        public string Equip(HudState s, CharacterRecord c, int slot) => MockWorld.Equip(s, c, slot);
        public string Unequip(HudState s, CharacterRecord c, int kind) => MockWorld.Unequip(s, c, kind);
        public string Repair(HudState s, int kind) => MockWorld.Repair(s, kind);
        public string RepairBag(HudState s, int slot) => MockWorld.RepairBag(s, slot);
        public string Open(HudState s, int slot, int count = 1) => MockWorld.Open(s, slot, count);
        public string Choose(HudState s, int slot, int box, int kind) => MockWorld.Choose(s, slot, box, kind);
        public string Pick(HudState s, int slot, int box, int item) => MockWorld.Pick(s, slot, box, item);
        /// <summary>Mở món xong ngay trong <see cref="Open"/>.</summary>
        public bool OpenWaiting => false;
        /// <summary>Không có server để hỏi: bảng chi tiết dùng thưởng tự tính.</summary>
        public bool AskBonus(int kind, int bagSlot, int stashSlot, out int place, out int slot)
        {
            place = slot = -1;
            return false;
        }
        public event Action<GearBonusRow> BonusArrived
        {
            add { }
            remove { }
        }
        public string Use(HudState s, int slot) => MockWorld.Use(s, slot);
        public string UseMany(HudState s, int slot, int count) => MockWorld.UseMany(s, slot, count);
        public bool CanUseMany => true;
        public string Drop(HudState s, int slot) => MockWorld.Drop(s, slot);
        public void Sort(HudState s) => MockWorld.Sort(s);
        public string ClaimMail(HudState s, MailState.Mail m) => MockWorld.ClaimMail(s, m);
        public string EnterRegion(HudState s, int region) => MockWorld.EnterRegion(s, region);
        public string AddPoints(HudState s, int stat, int amount) => MockWorld.AddPoints(s, stat, amount);
        public string UpgradeSkill(HudState s, int skill, int amount) => MockSkills.Upgrade(s, skill, amount);
        public void OpenedPanel(int panel) { }
        public void HideHat(CharacterRecord c) { }
        public string EndExpLock(HudState s)
        {
            long now = GameClock.UtcNowMs;
            var left = new System.Collections.Generic.List<EffectState.TimedEffect>();
            foreach (EffectState.TimedEffect e in s.Effects.Active)
                if (e.Kind != Games.UI.Specs.HudEffectSpec.ExpLockKind)
                    left.Add(new EffectState.TimedEffect { Kind = e.Kind, MsLeft = s.Effects.Left(e, now) });
            s.Effects.Set(left);
            return "";
        }
        public void HideCostume(HudState s, CharacterRecord c) => MockWorld.Dress(s, c);
        public void HideStats(HudState s, bool hide) => s.Character.StatsHidden = hide;
        public string Sell(HudState s, int slot, int quantity, long price, int currency) => MockWorld.Sell(s, slot, quantity, price, currency);
        public void OpenTitles(HudState s) { }
        public string WearTitle(HudState s, int title)
        {
            s.Titles.Worn = title > 0 ? title : -1;
            return "";
        }
        public IPlayerFeed Players(MapData map) => MockPlayers.Count > 0 ? new MockPlayers(map) : null;
    }
}
