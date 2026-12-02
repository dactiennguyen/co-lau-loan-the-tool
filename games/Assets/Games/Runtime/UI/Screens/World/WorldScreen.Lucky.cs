using System.Collections.Generic;
using Games.Core.Net;
using Games.Core.World;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        RemoteLuckyFlip _lucky;
        int _luckyGeneration = -1;

        // Chế độ Online (bước 6): Lật hình may mắn của cửa sổ Sự kiện (game-server/docs/rules/lucky.md). Kết quả tới lúc màn ẩn
        // (trong trận) thì lấy lại khi hiện.
        void AttachLucky(RemoteLuckyFlip lucky)
        {
            if (_lucky == lucky) return;
            if (_lucky != null) _lucky.Result -= OnLuckyResult;
            _lucky = lucky;
            _hud.LuckyHandler = null;
            if (_lucky == null) return;
            if (_luckyGeneration != _lucky.Generation) _hud.State.Lucky.Drop(); // phiên mới: bỏ lần chờ của phiên cũ
            _luckyGeneration = _lucky.Generation;
            _lucky.Result += OnLuckyResult;
            RemoteLuckyFlip l = _lucky;
            _hud.LuckyHandler = (mode, cell) => l.Send(mode, cell) ? "" : RemoteWorldSource.Lost;
            LuckyResult missed = _lucky.TakeResult();
            if (missed != null) OnLuckyResult(missed);
        }

        void OnLuckyResult(LuckyResult r)
        {
            UiWait.Hide();
            _hud.State.Lucky.Result(r.Ok, r.Cell, Cards(r.Board), Cards(r.Rewards), r.Text);
        }

        /// <summary>Thẻ của server → mã của client (<see cref="RemoteWorldSource.ClientItemId"/>).</summary>
        static List<LuckyBoard.Card> Cards(List<LuckyCard> list)
        {
            var cards = new List<LuckyBoard.Card>(list.Count);
            foreach (LuckyCard c in list)
                cards.Add(new LuckyBoard.Card(RemoteWorldSource.ClientItemId(c.ItemId), c.Name, (int)System.Math.Min(c.Quantity, int.MaxValue), c.Locked));
            return cards;
        }
    }
}
