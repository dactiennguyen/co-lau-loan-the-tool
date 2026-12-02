using System;
using Games.Core.Specs;
using Games.Core.World;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        /// <summary>
        /// Nút của Pháp sư (NPC 161) mở cửa sổ ở client (game gốc: <c>s2c/96</c>, <c>s2c/1258</c>, <c>s2c/1260</c> mở
        /// <c>sqjf</c> / <c>sqad</c>). Online: menu của server, chỉ bắt nút lá và không gửi lựa chọn. Offline: menu dựng ở client.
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
                        _hud.OpenSmith(mode);
                        return false;
                    }
                    if (server == null && SmithMenu.Sub(row) is var rows && rows != null)
                    {
                        e.ShowSay(npc, "", SmithMenu.Greeting, rows);
                        return false;
                    }
                }
                return server != null && server(npc, row);
            };
            if (e.TalkOverride == null)
                e.TalkOverride = npc =>
                {
                    if (npc.Place.id != SmithSpec.Npc) return false;
                    e.ShowSay(npc.Place.id, "", SmithMenu.Greeting, SmithMenu.Root);
                    return true;
                };
        }
    }
}
