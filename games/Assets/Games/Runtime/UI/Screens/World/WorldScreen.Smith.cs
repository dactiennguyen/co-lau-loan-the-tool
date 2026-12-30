using System;
using Games.Core.Smith;
using Games.Core.SmithNpc;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        /// <summary>
        /// Nút của Pháp sư (NPC 161) mở cửa sổ ở client (game gốc: <c>s2c/96</c>, <c>s2c/1258</c>, <c>s2c/1260</c> mở
        /// <c>sqjf</c> / <c>sqad</c>). Online: menu của server, chỉ bắt nút lá và không gửi lựa chọn. Menu có cả Nâng cấp [Thường] và [Cẩn thận]
        /// thì cửa sổ có công tắc đổi kiểu. Offline: menu dựng ở client
        /// (<see cref="SmithNpcMenu"/>).
        /// </summary>
        void HookSmith()
        {
            MapEntityLayer e = _view.Entities;
            _hud.Smith = App != null ? App.Services.Smith : null;
            Func<uint, byte, bool> server = e.ChooseOverride;
            e.ChooseOverride = (npc, row) =>
            {
                if (npc == SmithSpec.Npc)
                {
                    if (SmithMenu.ModeOf(SmithMenu.LabelOf(e.Dialog?.Rows, row)) is SmithMode mode)
                    {
                        _hud.OpenSmith(mode, SmithMenu.HasBothUpgrades(e.Dialog?.Rows));
                        return false;
                    }
                    if (server == null && SmithNpcMenu.Sub(row) is var rows && rows != null)
                    {
                        e.ShowSay(npc, "", SmithNpcMenu.Greeting, rows);
                        return false;
                    }
                }
                return server != null && server(npc, row);
            };
            if (e.TalkOverride == null)
                e.TalkOverride = npc =>
                {
                    if (npc.Place.id != SmithSpec.Npc) return false;
                    e.ShowSay(npc.Place.id, "", SmithNpcMenu.Greeting, SmithNpcMenu.Root);
                    return true;
                };
        }
    }
}
