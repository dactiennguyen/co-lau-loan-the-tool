using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.Core.Spend;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        /// <summary>Tab Mốc tiêu của Phúc lợi (docs/app/hud-windows.md#tab-mốc-tiêu).</summary>
        public SpendState Spend { get; } = new SpendState(SpendKind.Spend);

        /// <summary>Tab Mốc nạp của Phúc lợi (docs/app/hud-windows.md#tab-mốc-nạp).</summary>
        public SpendState Topup { get; } = new SpendState(SpendKind.Topup);

        /// <summary><see cref="Spend"/> hay <see cref="Topup"/> theo loại.</summary>
        public SpendState Milestones(SpendKind kind) => kind == SpendKind.Topup ? Topup : Spend;

        /// <summary>Chấm đỏ của nút Phúc lợi trên HUD: tab nào của Phúc lợi có quà nhận được.</summary>
        public bool WelfareButtonDot => Welfare.Dot || Spend.Ready || Topup.Ready;
    }

    /// <summary>Một tab mốc của Phúc lợi (Mốc tiêu hay Mốc nạp, theo <see cref="Kind"/>).</summary>
    public sealed class SpendState
    {
        public SpendState(SpendKind kind) => Kind = kind;

        public SpendKind Kind { get; }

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
