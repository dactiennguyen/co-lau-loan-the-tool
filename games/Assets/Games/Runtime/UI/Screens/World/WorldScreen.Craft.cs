using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Craft;
using Games.Core.Smith;

namespace Games.UI.Screens
{
    /// <summary>Chế tạo ở Pháp sư: bắt nút của hộp thoại NPC, chờ bảng công thức, mở cửa sổ Chế tạo.</summary>
    sealed class WorldCraft
    {
        public WorldCraft(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        GameApp App => Host.Game;

        /// <summary>
        /// Nút Chế tạo của Pháp sư (NPC 161). Online: menu của server tới Chế tạo cánh / Nón, Áo, Vũ khí, Nhẫn, Giày, Dây chuyền / Chế
        /// Băng Kiếm, server trả "chưa mở" cho các nút lá đó nên client bắt lại: menu bậc do client hiện (như <c>s2c/57</c> game gốc, lời
        /// đo CR1), bậc và cánh, Băng Kiếm mở cửa sổ (<c>s2c/99</c>). Offline: cả cây menu ở client (nút gốc trong
        /// <see cref="Games.Core.SmithNpc.SmithNpcMenu.Root"/>). Bảng công thức hỏi một lần khi chọn Chế tạo (hay lúc bấm nút lá nếu chưa có).
        /// </summary>
        internal void Hook()
        {
            MapEntityLayer e = Host._view.Entities;
            WorldHud hud = Host._hud;
            hud.CraftServer = App != null ? App.Services.Craft : null;
            hud.CraftCharacter = () => App != null ? App.Character : null;
            bool online = Host._remote != null;
            string gearType = null;
            Func<uint, byte, bool> inner = e.ChooseOverride;
            e.ChooseOverride = (npc, row) =>
            {
                if (npc == SmithSpec.Npc)
                {
                    string label = SmithMenu.LabelOf(e.Dialog?.Rows, row);
                    if (label == CraftSpec.MenuRoot) hud.Craft?.EnsureRecipes();
                    if (!online && label == CraftSpec.MenuGear)
                    {
                        e.ShowSay(npc, "", CraftSpec.GearAsk, CraftMenu.GearTypeRows);
                        return false;
                    }
                    CraftAction action = CraftMenu.ActionOf(label, out int index);
                    if (action == CraftAction.GearType) gearType = CraftSpec.GearTypes[index];
                    if (action != CraftAction.None)
                    {
                        string type = gearType;
                        WithRecipes(list => RunCraft(e, npc, action, index, type, list));
                        return false;
                    }
                }
                return inner != null && inner(npc, row);
            };
        }

        /// <summary>Chạy <paramref name="run"/> với bảng công thức: có rồi thì chạy ngay, chưa có thì hỏi và chạy khi bảng tới.</summary>
        void WithRecipes(Action<IReadOnlyList<CraftRecipe>> run)
        {
            ICraftService craft = Host._hud.Craft;
            if (craft == null)
            {
                Host._hud.CraftToast(WorldHud.NotConnected);
                return;
            }
            if (craft.Recipes != null)
            {
                run(craft.Recipes);
                return;
            }
            // Chỉ một lần chờ bảng: bấm lại (hay bảng bị từ chối rồi bấm lại) thay lần chờ cũ, không chồng nhiều handler mở cùng lúc.
            DropWait();
            void Ready()
            {
                DropWait();
                if (craft.Recipes != null && Host._view != null) run(craft.Recipes);
            }
            _craftWait = (craft, Ready);
            craft.RecipesChanged += Ready;
            if (!craft.EnsureRecipes())
            {
                DropWait();
                Host._hud.CraftToast(RemoteWorldSource.Lost);
            }
        }

        (ICraftService service, Action handler) _craftWait;

        /// <summary>Bỏ lần chờ bảng công thức đang treo (bấm lại, rời bản đồ, đổi phiên).</summary>
        internal void DropWait()
        {
            if (_craftWait.service != null) _craftWait.service.RecipesChanged -= _craftWait.handler;
            _craftWait = default;
        }

        void RunCraft(MapEntityLayer e, uint npc, CraftAction action, int index, string gearType, IReadOnlyList<CraftRecipe> list)
        {
            switch (action)
            {
                case CraftAction.Wings:
                    Host._hud.OpenCraft(CraftKind.Wings, list.Where(r => r.Group == CraftRecipe.Wings));
                    break;
                case CraftAction.IceSword:
                    Host._hud.OpenCraft(CraftKind.IceSword, list.Where(r => r.Group == CraftRecipe.IceSword));
                    break;
                case CraftAction.GearType:
                {
                    List<CraftRecipe> tiers = CraftMenu.Tiers(list, gearType);
                    e.ShowSay(npc, "", CraftMenu.TierText(tiers, gearType), CraftMenu.TierRows(tiers, gearType), local: true);
                    break;
                }
                case CraftAction.GearTier:
                {
                    List<CraftRecipe> tiers = CraftMenu.Tiers(list, gearType);
                    if (index >= 0 && index < tiers.Count) Host._hud.OpenCraft(CraftKind.Gear, new[] { tiers[index] });
                    break;
                }
            }
        }
    }
}
