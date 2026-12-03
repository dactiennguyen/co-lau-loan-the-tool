using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        /// <summary>
        /// Nút Chế tạo của Pháp sư (NPC 161). Online: menu của server tới Chế tạo cánh / Nón, Áo, Vũ khí, Nhẫn / Chế Băng Kiếm / Đổi Băng
        /// Tâm, server trả "chưa mở" cho các nút lá đó nên client bắt lại: menu bậc và menu đổi do client hiện (như <c>s2c/57</c> game
        /// gốc), bậc và cánh, Băng Kiếm mở cửa sổ (<c>s2c/99</c>), nút đổi gửi Craft ngay. Offline: cả cây menu ở client (nút gốc trong
        /// <see cref="SmithMenu.Root"/>). Bảng công thức hỏi một lần khi chọn Chế tạo (hay lúc bấm nút lá nếu chưa có).
        /// </summary>
        void HookCraft()
        {
            MapEntityLayer e = _view.Entities;
            _hud.CraftServer = App != null ? App.Services.Craft : null;
            _hud.CraftCharacter = () => App != null ? App.Character : null;
            bool online = _remote != null;
            string gearType = null;
            Func<uint, byte, bool> inner = e.ChooseOverride;
            e.ChooseOverride = (npc, row) =>
            {
                if (npc == SmithSpec.Npc)
                {
                    string label = SmithMenu.LabelOf(e.Dialog?.Rows, row);
                    if (label == CraftSpec.MenuRoot) _hud.Craft?.EnsureRecipes();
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
            ICraftService craft = _hud.Craft;
            if (craft == null)
            {
                _hud.CraftToast(WorldHud.NotConnected);
                return;
            }
            if (craft.Recipes != null)
            {
                run(craft.Recipes);
                return;
            }
            // Chỉ một lần chờ bảng: bấm lại (hay bảng bị từ chối rồi bấm lại) thay lần chờ cũ, không chồng nhiều handler mở cùng lúc.
            DropCraftWait();
            void Ready()
            {
                DropCraftWait();
                if (craft.Recipes != null && _view != null) run(craft.Recipes);
            }
            _craftWait = (craft, Ready);
            craft.RecipesChanged += Ready;
            if (!craft.EnsureRecipes())
            {
                DropCraftWait();
                _hud.CraftToast(RemoteWorldSource.Lost);
            }
        }

        (ICraftService service, Action handler) _craftWait;

        /// <summary>Bỏ lần chờ bảng công thức đang treo (bấm lại, rời bản đồ, đổi phiên).</summary>
        void DropCraftWait()
        {
            if (_craftWait.service != null) _craftWait.service.RecipesChanged -= _craftWait.handler;
            _craftWait = default;
        }

        void RunCraft(MapEntityLayer e, uint npc, CraftAction action, int index, string gearType, IReadOnlyList<CraftRecipe> list)
        {
            switch (action)
            {
                case CraftAction.Wings:
                    _hud.OpenCraft(CraftKind.Wings, list.Where(r => r.Group == CraftRecipe.Wings));
                    break;
                case CraftAction.IceSword:
                    _hud.OpenCraft(CraftKind.IceSword, list.Where(r => r.Group == CraftRecipe.IceSword));
                    break;
                case CraftAction.GearType:
                {
                    List<CraftRecipe> tiers = CraftMenu.Tiers(list, gearType);
                    e.ShowSay(npc, "", CraftMenu.TierText(tiers, gearType), CraftMenu.TierRows(tiers, gearType));
                    break;
                }
                case CraftAction.GearTier:
                {
                    List<CraftRecipe> tiers = CraftMenu.Tiers(list, gearType);
                    if (index >= 0 && index < tiers.Count) _hud.OpenCraft(CraftKind.Gear, new[] { tiers[index] });
                    break;
                }
                case CraftAction.ExchangeMenu:
                {
                    CraftRecipe r = CraftMenu.ExchangeRecipe(list);
                    if (r == null) return;
                    string outName = ItemArt.Catalog?.Get((int)r.Item)?.name ?? "";
                    e.ShowSay(npc, "", CraftMenu.ExchangeText(r, outName, _hud.CountInBag(r.Inputs[0].Item)), CraftMenu.ExchangeMenuRows);
                    break;
                }
                case CraftAction.Exchange:
                {
                    CraftRecipe r = CraftMenu.ExchangeRecipe(list);
                    if (r != null) _hud.CraftNow(r.Id, index);
                    break;
                }
            }
        }
    }
}
