using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Lucky;

namespace Games.UI.Screens
{
    /// <summary>Lật hình may mắn của cửa sổ Sự kiện nối server.</summary>
    sealed class WorldLucky
    {
        RemoteLuckyFlip _lucky;
        int _luckyGeneration = -1;

        public WorldLucky(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        // Chế độ Online (bước 6): Lật hình may mắn của cửa sổ Sự kiện (game-server/docs/rules/lucky.md). Kết quả tới lúc màn ẩn
        // (trong trận) thì lấy lại khi hiện.
        internal void Attach(RemoteLuckyFlip lucky)
        {
            if (_lucky == lucky) return;
            if (_lucky != null)
            {
                _lucky.Result -= OnLuckyResult;
                _lucky.MilestonesChanged -= OnMilestones;
            }
            _lucky = lucky;
            Host._hud.LuckyHandler = null;
            Host._hud.LuckyOpened = null;
            if (_lucky == null) return;
            if (_luckyGeneration != _lucky.Generation) Host._hud.State.Lucky.Drop(); // phiên mới: bỏ lần chờ của phiên cũ
            _luckyGeneration = _lucky.Generation;
            _lucky.Result += OnLuckyResult;
            _lucky.MilestonesChanged += OnMilestones;
            RemoteLuckyFlip l = _lucky;
            Host._hud.LuckyHandler = (mode, cell) => l.Send(mode, cell) ? "" : RemoteWorldSource.Lost;
            Host._hud.LuckyOpened = () => l.RequestMilestones();
            LuckyResult missed = _lucky.TakeResult();
            if (missed != null) OnLuckyResult(missed);
            OnMilestones(_lucky.Event); // gói lúc vào game tới trước khi màn bản đồ nghe
        }

        void OnMilestones(LuckyEventInfo e) => Host._hud.State.Lucky.SetEvent(Event(e));

        /// <summary>Thưởng mốc của server → mã món của client.</summary>
        internal static LuckyBoard.MilestoneEvent Event(LuckyEventInfo e)
        {
            if (e == null || e.State == LuckyEventState.Off) return LuckyBoard.MilestoneEvent.None;
            var list = new List<LuckyBoard.Milestone>(e.Milestones.Count);
            foreach (LuckyMilestone m in e.Milestones)
                list.Add(new LuckyBoard.Milestone((int)System.Math.Min(m.Id, int.MaxValue), (int)System.Math.Min(m.Need, int.MaxValue), m.Sent, Cards(m.Items)));
            long Ms(ulong v) => (long)System.Math.Min(v, long.MaxValue);
            return new LuckyBoard.MilestoneEvent(e.State, Ms(e.StartMs), Ms(e.EndMs), (int)System.Math.Min(e.Flips, int.MaxValue), list);
        }

        void OnLuckyResult(LuckyResult r)
        {
            UiWait.Hide();
            Host._hud.State.Lucky.Result(r.Ok, r.Cell, Cards(r.Board), Cards(r.Rewards), r.Text);
        }

        /// <summary>Thẻ của server → mã của client (<see cref="ServerItemIds.ClientItemId"/>).</summary>
        static List<LuckyBoard.Card> Cards(IReadOnlyList<LuckyCard> list)
        {
            var cards = new List<LuckyBoard.Card>(list.Count);
            foreach (LuckyCard c in list)
                cards.Add(new LuckyBoard.Card(ServerItemIds.ClientItemId(c.ItemId), c.Name, (int)System.Math.Min(c.Quantity, int.MaxValue), c.Locked));
            return cards;
        }
    }
}
