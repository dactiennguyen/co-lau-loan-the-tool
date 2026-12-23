using System;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.Core.Snow;
using Games.Core.Spend;
using Games.Core.Text;
using Games.UI.Screens;
using UnityEngine.UI;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        static SpendMilestone SnowRow(uint id, uint need, int status, params LuckyCard[] items) => new SpendMilestone(id, need, status, items);

        static SnowInfo SnowSample(bool cleanup)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            const long Day = 86_400_000;
            LuckyCard Card(uint id, uint n, bool locked = true) => new LuckyCard(id, "", n, locked);
            return new SnowInfo
            {
                State = cleanup ? SnowState.Cleanup : SnowState.Running, Name = "Sự kiện Noel",
                EndMs = (ulong)(now + (cleanup ? -Day : 9 * Day + Day / 2)), CloseMs = (ulong)(now + (cleanup ? 2 * Day + Day / 2 : 12 * Day)),
                Npc = new SnowNpc(900, "Cây Thông Noel", 1, 512, 672, 3),
                Token = new SnowToken(821, "Hoa Tuyết", 5, false, 1, 2, 8),
                Recipes = new[]
                {
                    new SnowRecipe(823, "Hộp Quà Tuyết Đỏ", 10000, 1, new[] { Card(819, 1), Card(818, 1), Card(817, 1) }),
                    new SnowRecipe(824, "Hộp Quà Tuyết Xanh", 0, 1, new[] { Card(819, 1), Card(818, 1), Card(820, 1), Card(821, 1) }),
                },
                SnowItem = 822, SnowName = "Khối Tuyết", Built = 18, BuildTop = 50, Boxes = 120,
                BoxTables = new[]
                {
                    new SnowBoxTable(823, 120, new[]
                    {
                        SnowRow(1, 50, 2, Card(41, 100000), Card(416, 5)), SnowRow(2, 100, 1, Card(744, 1), Card(39, 5)), SnowRow(3, 200, 0, Card(802, 1), Card(417, 5)),
                        SnowRow(4, 300, 0, Card(745, 1), Card(418, 3)), SnowRow(5, 500, 0, Card(803, 1), Card(419, 2)),
                    }),
                    new SnowBoxTable(824, 35, new[]
                    {
                        SnowRow(6, 50, 0, Card(41, 100000), Card(416, 5)), SnowRow(7, 100, 0, Card(744, 1), Card(39, 5)), SnowRow(8, 200, 0, Card(802, 1), Card(417, 5)),
                        SnowRow(9, 300, 0, Card(745, 1), Card(418, 3)), SnowRow(10, 500, 0, Card(803, 1), Card(419, 2)),
                    }),
                },
                BuildRows = new[]
                {
                    SnowRow(1, 5, 2, Card(41, 50000), Card(39, 3)), SnowRow(2, 15, 1, Card(417, 3), Card(717, 3)), SnowRow(3, 30, 0, Card(746, 1)), SnowRow(4, 50, 0, Card(747, 1)),
                },
            };
        }

        static SnowRanking SnowRankingSample(string me)
        {
            string[] names = { "Tuyết Sơn", "BăngNhi", me, "LãngKhách", "HồngTuyết", "TiểuLong", "MinhNguyệt", "ThanhPhong", "ĐôngTà", "HànBăng" };
            uint[] blocks = { 248, 231, 205, 180, 152, 120, 96, 73, 50, 31 };
            var rows = new SnowRankRow[names.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = new SnowRankRow((uint)i + 1, 100 + (ulong)i, names[i], blocks[i]);
            return new SnowRanking(rows, 3, 205);
        }

        /// <summary>Sự kiện Noel (docs/app/hud-windows.md#sự-kiện-noel) với túi mẫu: hud-snow-craft, -boxes, -build, -ranking; đuôi -cleanup là ngày thu dọn,
        /// hud-snow-craft-quantity mở hộp số lượng, hud-snow-boxes-blue chọn bảng Hộp Quà Tuyết Xanh. Trả null: cửa sổ đã mở ở đây.</summary>
        static string MockSnow(WorldHud hud, string part)
        {
            HudState s = hud.State;
            s.Snow = SnowSample(part.EndsWith("-cleanup"));
            s.SnowRanking = SnowRankingSample(hud.Character != null ? hud.Character.name : "Bạn");
            s.SnowLimits = new[] { new SnowLimit(823, 996, 1000), new SnowLimit(824, 1000, 1000) };
            AfterShot.Add(() => (s.Snow, s.SnowRanking, s.SnowLimits) = (SnowInfo.Off, null, new SnowLimit[0]));
            s.Items.Bag.Clear();
            foreach ((int id, int n) in new[] { (819, 14), (818, 9), (817, 6), (821, 3), (822, 4) }) s.Items.Bag.Add(new ItemStack { ItemId = id, Quantity = n, Durability = -1 });
            hud.Open(part.StartsWith("snow-boxes") ? "snow-boxes" : part.StartsWith("snow-build") ? "snow-build" : part.StartsWith("snow-ranking") ? "snow-ranking" : "snow-craft");
            if (part.EndsWith("-quantity")) ClickDeep(FindDeep(hud.Windows.CurrentRoot, "Recipe 0"), L.T("snow.button.craft"));
            if (part.EndsWith("-blue")) Click(FindDeep(hud.Windows.CurrentRoot, "Box 824").GetComponent<Button>());
            return null;
        }
    }
}
