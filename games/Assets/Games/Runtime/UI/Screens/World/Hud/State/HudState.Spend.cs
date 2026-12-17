using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.Core.Spend;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        /// <summary>Tab Quà tri ân của Phúc lợi (docs/app/hud-windows.md#tab-quà-tri-ân).</summary>
        public SpendState Spend { get; } = new SpendState();
    }

    public sealed class SpendState
    {
        public SpendInfo Info { get; private set; } = SpendInfo.Off;

        /// <summary>Các mốc của <see cref="Info"/> theo kiểu thẻ Phúc lợi (mã món của client).</summary>
        public List<WelfareState.Milestone> Milestones { get; } = new List<WelfareState.Milestone>();

        public bool Shown => SpendBoard.Shown(Info);
        public bool Ready => SpendBoard.Ready(Info);

        public void Set(SpendInfo info)
        {
            Info = info ?? SpendInfo.Off;
            Milestones.Clear();
            foreach (SpendMilestone m in Info.Milestones)
            {
                var row = new WelfareState.Milestone { Id = m.Id, Need = (int)Math.Min(m.Need, int.MaxValue), State = m.Status };
                foreach (LuckyCard c in m.Items) row.Rewards.Add(Reward(c));
                Milestones.Add(row);
            }
        }

        /// <summary>Ô quà của một món do server gửi (mã món đổi sang mã của client).</summary>
        internal static WelfareState.Reward Reward(LuckyCard c)
        {
            int id = ServerItemIds.ClientItemId(c.ItemId);
            ItemDef d = ItemArt.Catalog?.Get(id);
            return new WelfareState.Reward
            {
                ItemId = id, Icon = d?.icon ?? -1, Name = c.Name.Length > 0 ? c.Name : d?.name ?? "", Quantity = (int)Math.Min(c.Quantity, int.MaxValue), Locked = c.Locked,
            };
        }
    }
}
