using System.Collections.Generic;
using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudselfwindowcs
    public static class HudSelfSpec
    {
        public const float BoxX = 102, BoxY = 7;
        public static readonly Rect Box = new Rect(BoxX, BoxY, 864, 481);
        public static readonly Vector4 Grow = new Vector4(1, 2, 1.5f, 1);
        public static readonly Rect Page = new Rect(0, 0, 864, 481);
        public const float BatchScale = HudStageSpec.Width / 1079f;
        public const float PanelBatchX = 122, PanelBatchY = 71, PanelW = 250, PanelH = 385;
        public static readonly Rect LeftPanel = new Rect(PanelBatchX * BatchScale - BoxX, HudStageSpec.Height - (PanelBatchY + PanelH) * BatchScale - BoxY, PanelW * BatchScale, PanelH * BatchScale);

        public const float ElementBatchX = 132, ElementBatchBottom = 426, ElementSize = 23;
        public static readonly Rect ElementRect = new Rect(ElementBatchX * BatchScale - BoxX, HudStageSpec.Height - (ElementBatchBottom + ElementSize) * BatchScale - BoxY,
            ElementSize * BatchScale, ElementSize * BatchScale);

        public const float NameBatchX = 155, NameBatchTop = 446, NameBatchW = 207, TextBox = 17;
        public const float NameSize = 14 * BatchScale, IdSize = 14 * BatchScale;
        public const string Ellipsis = "...";
        public static readonly Rect Name = new Rect(NameBatchX * BatchScale - BoxX, HudStageSpec.Height - NameBatchTop * BatchScale - BoxY, NameBatchW * BatchScale, TextBox * BatchScale);
        public static readonly Rect Id = new Rect(82.1f, 73.4f, 94 * BatchScale, 16 * BatchScale);
        public static readonly Rect CopyRect = new Rect(180.1f, 71.4f, 20 * BatchScale, 20 * BatchScale);

        // docs/app/hud-windows.md#ô-vật-phẩm-bản-thân-túi-đồ
        public static class Grid
        {
            public const float Shrink = BatchScale;
            public const float Cell = 48, Step = 50;
        }

        // docs/app/hud-windows.md#ô-vật-phẩm-bản-thân-túi-đồ
        public static class Equip
        {
            public static readonly int[] Left = { 0, 1, 8, 2, 3 }, Right = { 4, 5, 9, 6, 7 };
            public const float BatchLeft = 132, BatchRight = 314, BatchBottom = 379;
            public const float Size = Grid.Cell * Grid.Shrink, Step = Grid.Step * Grid.Shrink;
            public const float LeftX = BatchLeft * Grid.Shrink - BoxX, RightX = BatchRight * Grid.Shrink - BoxX;
            public const float Top = HudStageSpec.Height - (BatchBottom + Grid.Cell) * Grid.Shrink - BoxY;
            public const string Placeholders = "ui/x1/equip_slot_placeholders";
            public const int PlaceholderCells = 10;
        }

        // docs/app/hud-windows.md#chỗ-nhân-vật-trong-hồ-sơ
        public static class Figure
        {
            /// <summary>Khung 84 × 81 ở (lề trái + (rộng cột trang bị − 54) / 2, lề trên + 125 + 5) của bảng nền (sqca.draw, sqfa.draw).</summary>
            public const int FrameInset = 54, FrameDy = 125 + 5;
            /// <summary>Chân (điểm BodyFoot của khung lật phải, nửa cỡ) so với góc trên-trái khung.</summary>
            public static readonly Vector2 FootInFrame = new Vector2((Games.Core.Art.SpriteSpec.CanvasWidth - CharacterRigSpec.BodyFoot.x) / CharacterRigSpec.SheetScale,
                CharacterRigSpec.BodyFoot.y / CharacterRigSpec.SheetScale);

            /// <summary>Chân so với góc trên-trái cột trang bị (đặt ở lề trái, lề trên của bảng nền) rộng <paramref name="equipW"/>; chia nguyên như Java.</summary>
            public static Vector2 Foot(int equipW) => new Vector2((equipW - FrameInset) / 2 + FootInFrame.x, FrameDy + FootInFrame.y);
        }

        /// <summary>Đỉnh cột trang bị trong Dialog trước khi thu, y xuống: (int)(505,165 − 500) + lề trên 44 (sqca.draw).</summary>
        public const float PanelLocalTop = 5 + 44;
        public static readonly Rect CharacterFoot = new Rect((PanelBatchX + Figure.Foot((int)PanelW).x) * BatchScale - BoxX,
            (PanelLocalTop + Figure.Foot((int)PanelW).y) * BatchScale - BoxY, 0, 0);
        public const float CharacterScale = 0.5f;
        /// <summary>Nhân vật thu cùng Dialog quanh góc trên-trái stage (sqat.a(Window, sql, Runnable)).</summary>
        public const float CharacterBoxScale = BatchScale;

        // docs/app/hud-windows.md#bản-thân-bố-cục-theo-dump-và-giả-lập
        public static class Bar
        {
            public const string HpIcon = "unclassified/i-heart", ExpIcon = "unclassified/i-star", GoldBarIcon = "unclassified/i-bean";
            public const string HpFill = "ui/x1/hud_bar_hp", GoldBarFill = "ui/x1/hud_bar_gold";
            public static readonly Vector2 HpIconSize = new Vector2(24, 22) * BatchScale, ExpIconSize = new Vector2(23, 22) * BatchScale, GoldBarIconSize = new Vector2(23, 22) * BatchScale;
            public const float IconBatchX = 132, BatchX = 158, TroughBatchY = 152, BatchStep = 24, TroughBatchH = 22, FillBatchH = 20, BatchW = 202;
            public const float IconX = IconBatchX * BatchScale - BoxX, X = BatchX * BatchScale - BoxX, W = BatchW * BatchScale, TroughH = TroughBatchH * BatchScale, H = FillBatchH * BatchScale;
            public const float HpTroughY = HudStageSpec.Height - (TroughBatchY + TroughBatchH) * BatchScale - BoxY, Step = BatchStep * BatchScale;
            public const float FillDy = (TroughBatchH - FillBatchH - 1) * BatchScale, TextH = TextBox * BatchScale, TextSize = 14 * BatchScale;
        }

        // docs/app/hud-windows.md#ô-vật-phẩm-bản-thân-túi-đồ
        public static class HideHat
        {
            public static readonly Rect Box = new Rect(26.7f, 391.1f, 26 * BatchScale, 26 * BatchScale);
            public static readonly Rect Label = new Rect(56.4f, 396.0f, 47 * BatchScale, 16 * BatchScale);
            public const float LabelSize = 14 * BatchScale;
        }

        /// <summary>Ẩn Cải Trang cùng hàng: x = mép phải ô Ẩn Nón (26 + 4 + chữ 47) + 14, cùng y (1.2.1 <c>com.g.i.sqp.g()</c> 0x335f2f8).</summary>
        public static class HideCostume
        {
            public const float Dx = 26 + 4 + 47 + 14, LabelW = 100;
            public static readonly Rect Box = new Rect(HideHat.Box.x + Dx * BatchScale, HideHat.Box.y, HideHat.Box.width, HideHat.Box.height);
            public static readonly Rect Label = new Rect(HideHat.Label.x + Dx * BatchScale, HideHat.Label.y, LabelW * BatchScale, HideHat.Label.height);
        }

        /// <summary>Ẩn Chỉ Số ở thẻ Chỉ số: góc dưới trái khung, cùng hàng với Ẩn Nón. Game gốc 1.2.1 đặt ngay dưới bảng chỉ số
        /// (<c>com.g.f.sqbx.P</c>); bảng của bản làm lại dài hơn một dòng (Danh Vọng) nên lấy hàng dưới cùng [project đặt, 19/12].</summary>
        public static class HideStats
        {
            public const float LabelW = 100;
            public static readonly Rect Box = new Rect(Stats.LeftX, HideHat.Box.y, HideHat.Box.width, HideHat.Box.height);
            public static readonly Rect Label = new Rect(Stats.LeftX + HideHat.Label.x - HideHat.Box.x, HideHat.Label.y, LabelW * BatchScale, HideHat.Label.height);
        }

        // docs/app/hud-windows.md#bản-thân-bố-cục-theo-dump-và-giả-lập
        public static class Money
        {
            // Game gốc: ba ô 160 cách 170 (dải rộng 500 đơn vị batch). Bản làm lại chỉ có Xu và Kim: hai ô chia đều dải đó.
            public const float BoxBatchX = 122, BoxBatchY = 30, BoxBatchH = 32, BatchGap = 10, BatchStrip = 500;
            public const float BoxBatchW = (BatchStrip - BatchGap) / 2, BatchStep = BoxBatchW + BatchGap;
            public const float X = BoxBatchX * BatchScale - BoxX, Y = HudStageSpec.Height - (BoxBatchY + BoxBatchH) * BatchScale - BoxY;
            public const float W = BoxBatchW * BatchScale, H = BoxBatchH * BatchScale, Step = BatchStep * BatchScale;
            public static readonly Vector2 XuIcon = new Vector2(24, 23), GoldIcon = new Vector2(33, 19);
            /// <summary>Đồng Kim vẽ giữa ô icon <see cref="GoldIcon"/> của game gốc (m-gold 33 × 19), cỡ như Xu; chữ số tiền giữ chỗ gốc [project đặt, 09/12].</summary>
            public static readonly Vector2 KimIcon = new Vector2(24, 24);
            public const float IconDx = 6, ValueGap = 3, ValueDy = 6, ValueBox = 20, ValueSize = 16 * BatchScale;
            public const string Plus = "ui/btn_coin_plus";
            // Người dùng 04/12: ảnh + nằm gọn trong ô, cách mép phải bằng cách trên/dưới (4); gốc đặt tâm ở phải ô − 6 nên thò ra 6.
            // Vùng chạm 40 cùng tâm với ảnh: đỉnh vùng chạm = ô − 4, ảnh = vùng chạm + 8.
            public const float PlusSize = 24, HitSize = 40, PlusMargin = (BoxBatchH - PlusSize) / 2, PlusRight = PlusSize + PlusMargin;
            public const float HitDy = (BoxBatchH - HitSize) / 2, PlusInHit = (HitSize - PlusSize) / 2, HitRight = PlusRight + PlusInHit;
        }

        public const float TabX = 385.0f, TabStep = 118 * BatchScale, TabY = 41.6f, TabW = 116 * BatchScale, TabH = 32 * BatchScale;

        public static readonly Rect PagePanel = new Rect(276.1f, 73.3f, 575 * BatchScale, 353 * BatchScale);

        // docs/app/hud-windows.md#lưới-túi-sqck
        public static class Bag
        {
            public const int Cols = 10;
            public const float PaneBatchX = 382, PaneBatchY = 71, PaneW = 575, PaneH = 353, Inset = 14;
            public const float CellBatchX = 38, CellBatchBottom = 288;
            public const float Cell = Grid.Cell * Grid.Shrink, Step = Grid.Step * Grid.Shrink;
            public const float ViewX = (PaneBatchX + Inset) * Grid.Shrink - BoxX;
            public const float ViewY = HudStageSpec.Height - (PaneBatchY + PaneH - Inset) * Grid.Shrink - BoxY;
            public const float ViewW = (PaneW - 2 * Inset) * Grid.Shrink, ViewH = (PaneH - 2 * Inset) * Grid.Shrink;
            public const float X = (PaneBatchX + CellBatchX) * Grid.Shrink - BoxX;
            public const float Y = HudStageSpec.Height - (PaneBatchY + CellBatchBottom + Grid.Cell) * Grid.Shrink - BoxY;
            public static readonly Rect SortButton = HudSkillTabSpec.Upgrade;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudselfwindowcs
        public static class Stats
        {
            public const float TitleSize = 15;
            public static readonly Rect PotentialTitle = new Rect(289.3f, 88, 220, 18);
            public static readonly Rect Potential = new Rect(730.5f, 88, 100, 18);
            public const float LeftX = 289.3f, RightX = 563.8f, TopY = 113, BottomY = 157.4f, LeftW = 267.7f, RightW = 265.5f, CardH = 36.7f;
            public const float NameDx = 6, NameW = 140, ValueInset = 140, ValueW = 104, TextSize = 16;
            public const float PlusInset = 29, PlusDy = 6.7f, PlusSize = 23.4f;
            public const string Line = "ui/x1/list_row_bg";
            public static readonly Rect LineRect = new Rect(289.3f, 205, 541, 1.2f);
            public static readonly Rect StatsTitle = new Rect(289.3f, 213, 220, 18);
            public const int RowTop = 236, RowStep = 20;
            public const float RowLeftX = 289.3f, RowRightX = 562.6f, ValueLeftX = 449.3f, ValueRightX = 721.6f;
            public const float RowNameW = 160, RowValueW = 100, RowH = 18;

            /// <summary>Dòng chỉ số lúc chưa có dữ liệu (danh sách mới mỗi lần gọi).</summary>
            public static List<KeyValuePair<string, string>> Defaults => new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>(L.T("self.stat.strength"), "0"),
                new KeyValuePair<string, string>(L.T("self.stat.agility"), "0"),
                new KeyValuePair<string, string>(L.T("self.stat.attack"), "0"),
                new KeyValuePair<string, string>(L.T("self.stat.accuracy"), "0"),
                new KeyValuePair<string, string>(L.T("self.stat.hp"), "0"),
                new KeyValuePair<string, string>(L.T("self.stat.inner"), "0"),
                new KeyValuePair<string, string>(L.T("self.stat.vitality"), "0"),
                new KeyValuePair<string, string>(L.T("self.stat.defense"), "0"),
                new KeyValuePair<string, string>(L.T("self.stat.dodge"), "0"),
                new KeyValuePair<string, string>(L.T("self.stat.crit"), "0%"),
            };
        }

        // docs/remake/portrait-mode.md#cửa-sổ: Bản thân khi dọc. Toạ độ tính từ góc trên-trái khung (Dialog dọc không nới, tỉ lệ 1).
        // Nguồn: giả lập com.g.e.sqca.h 1.1.2 0x29df3f4 (sqo.g = 1, sqo.f() = 1068 bề ngang quy về ngang, sqo.d() Android),
        // sqp.draw 0x30943d8, sqp.a(I) 0x3086824, sqca.draw 0x2a0da18, sqck.layout 0x37823b0, sqax.draw 0x36dc9f0, sqfb.draw 0x38db6e8,
        // sqfb.a(Batch,IIF) 0x38dfd4c; cây Frida P-char*.tw.log (1.2.0 e.sqcb) cho các actor.
        public static class Portrait
        {
            /// <summary>Rộng nội dung = min(stage rộng, (int)(sqo.f() · 0,82)) − 20 − 20 (sqca.h); máy 1068 → 460.</summary>
            public const float ContentW = 460, W = ContentW + 40, H = 44 + 290 + 8 + 342 + 88 + 20;
            /// <summary>sqca.n = rộng nội dung − sqp.a(), sqp.a() 0x3087b0c = rãnh hud_bar_trough 202 + 44.</summary>
            public const float EquipW = ContentW - (202 + 44);
            public const float PanelX = 20, PanelTopY = 44;
            public static readonly Rect Panel = new Rect(PanelX, PanelTopY, ContentW, 290);
            // sqp.draw với s = EquipW, y lên trong sqp đổi sang y xuống.
            public static readonly Rect ElementRect = new Rect(PanelX + 10, PanelTopY + 7, 23, 23);
            public static readonly Rect Name = new Rect(PanelX + 33, PanelTopY + 10, EquipW - 43, 17);
            public const float NameSize = 14, IdSize = 14;
            // Frida P-char.tw.log v.sqav (84, 208) 86 × 22: Label 62 × 16 ở (84, 211), nút chép 20 × 20 ở (150, 209).
            public static readonly Rect Id = new Rect(84, 76, 62, 16);
            public static readonly Rect CopyRect = new Rect(150, 74, 20, 20);

            public static class Equip
            {
                public const float LeftX = PanelX + 10, RightX = PanelX + EquipW - 58, Top = PanelTopY + 29, Size = 48, Step = 50;
            }

            // Thanh: icon (x + s + 8), rãnh (x + s + 34) 202 × 22, đỉnh rãnh = đỉnh ô trang bị, bước 24; chữ giữa rãnh, đỉnh = đỉnh thanh.
            public static class Bar
            {
                public const float IconX = PanelX + EquipW + 8, X = PanelX + EquipW + 34, W = 202, TroughH = 22, H = 20;
                public const float HpTroughY = PanelTopY + 29, Step = 24, FillDy = 1, TextH = 17, TextSize = 14;
                public static readonly Vector2 HpIconSize = new Vector2(24, 22), ExpIconSize = new Vector2(23, 22), GoldBarIconSize = new Vector2(23, 22);
            }

            // Frida P-char.tw.log CheckBox (242, 286): Image 26 × 26, Label 47 × 16 ở (272, 291).
            public static class HideHat
            {
                public static readonly Rect Box = new Rect(242, 151, 26, 26);
                public static readonly Rect Label = new Rect(272, 156, 47, 16);
                public const float LabelSize = 14;
            }

            public static class HideCostume
            {
                public static readonly Rect Box = new Rect(HideHat.Box.x + HudSelfSpec.HideCostume.Dx, HideHat.Box.y, HideHat.Box.width, HideHat.Box.height);
                public static readonly Rect Label = new Rect(HideHat.Label.x + HudSelfSpec.HideCostume.Dx, HideHat.Label.y, HudSelfSpec.HideCostume.LabelW, HideHat.Label.height);
            }

            // docs/app/hud-windows.md#chỗ-nhân-vật-trong-hồ-sơ: Dialog dọc tỉ lệ 1, cột trang bị ở (PanelX, PanelTopY) của khung.
            public static readonly Rect CharacterFoot = new Rect(PanelX + Figure.Foot((int)EquipW).x, PanelTopY + Figure.Foot((int)EquipW).y, 0, 0);

            // sqca.draw: sqdn.a(Batch, bảng.x + 20, bảng.y + 20 + 48, bảng.rộng − 40, dọc) → ba ô (int)((460 − 20) / 3) = 146, cách 10, cao 32
            // Bản làm lại chỉ có Xu và Kim: hai ô (460 − 10) / 2 = 225 chia đều bề rộng 460 đó.
            public static class Money
            {
                // sqca.draw truyền y = bảng.getY() + 20 + 48 cho sqdn.a(Batch, IIIZ) 0x381c0c4, rồi NinePatch.draw(x, y, 146, 32) (giả lập).
                // getY() là toạ độ trong Table cha (đặt ở y 6, hàng đáy Dialog, Frida P-char.tw.log) mà batch vẽ theo stage, nên ô nằm thấp
                // hơn bảng 6: đỉnh ô = H − 20 − 48 − 32 + 6 (máy: ô 833..865 y xuống, khung 135 → 698).
                public const float X = 20, BoxH = 32, Y = H - 20 - 48 - BoxH + HudPortraitDialogSpec.BottomRow, W = 225, Step = 235, ValueSize = 16;
                // Nút + com.g.f.sqa.a(F,F,F) 0x2e80f2c: actor 40 ở (round(phải − 26), round(đáy + 16 − 20)) theo toạ độ stage của bảng
                // → Frida P-char.tw.log f.sqa (140, 205 y lên) = đỉnh 688 = đỉnh ô − 10; ảnh btn_coin_plus 24 vẽ ở getY() + 8 (0x2e8169c) cũng lệch 6
                // như ô → đỉnh ảnh = đỉnh actor + 14 (máy: tâm + trùng tâm ô).
                public const float HitDy = -4 - HudPortraitDialogSpec.BottomRow, PlusInHit = 8 + HudPortraitDialogSpec.BottomRow;
            }

            // Frida P-char.tw.log v.sqfn: 3 TextButton 116 × 32 ở x 73 + 118n, đỉnh 477 (khung 135).
            public const float TabX = 73, TabStep = 118, TabY = 342, TabW = 116, TabH = 32;
            /// <summary>Stack 460 × 310 dưới hàng tab (sqca.h: ô 460 × 342, padTop 8).</summary>
            public static readonly Rect PagePanel = new Rect(20, 374, ContentW, 310);

            public static class Bag
            {
                public const int Cols = 8;
                public const float Inset = 14;
                public const float ViewX = 20 + Inset, ViewY = 374 + Inset, ViewW = ContentW - 2 * Inset, ViewH = 310 - 2 * Inset;
                /// <summary>sqck.j() = (rộng − (8 · 48 + 7 · 2)) / 2 = 17 (cột = sqfe.a(432, 48, 2) = 8); sqck.a() = 3.</summary>
                public const float X = ViewX + 17, Y = ViewY + 3;
                // Frida v.sqfj (340, 871) 140 × 42.
                public static readonly Rect SortButton = new Rect(340, 736, 140, 42);
            }

            // sqax.draw ở rộng 432, cao 282 (gốc nội dung (34, 388)): thẻ rộng (int)((W − 5) / 2), cột phải ở W − rộng thẻ.
            public static class Stats
            {
                public const float X = Bag.ViewX, Y = Bag.ViewY, W = Bag.ViewW, LineH = 20, TitleSize = 16, TextSize = 16;
                public static readonly Rect PotentialTitle = new Rect(X, Y, 220, LineH);
                public static readonly Rect Potential = new Rect(X + W - 100, Y, 100, LineH);
                public const float CardW = 213, CardH = 40, CardRightX = X + W - CardW, CardTopY = Y + 25, CardStep = 45;
                public const float NameDx = 5, ValueRight = 174, PlusDx = 184, PlusDy = 8, PlusSize = 24, TextDy = 10;
                public static readonly Rect LineRect = new Rect(X, Y + 119, W, 1);
                public static readonly Rect StatsTitle = new Rect(X, Y + 125, 220, LineH);
                public const float RowTop = Y + 150, RowStep = 20, RowLeftX = X, RowRightX = X + 219, ValueLeftRight = X + 203, ValueRightRight = X + 422;
                public const float RowNameW = 160, RowValueW = 100;
            }

            /// <summary>Ẩn Chỉ Số: cột phải của bảng chỉ số, ngang dòng Danh Vọng (dòng 6, cột phải chỉ có 5 dòng); dưới dòng đó không
            /// còn chỗ cho ô 26 [project đặt, 19/12].</summary>
            public static class HideStats
            {
                const int Row = 5;
                public static readonly Rect Box = new Rect(Stats.RowRightX, Stats.RowTop + Stats.RowStep * Row + (Stats.LineH - 26) / 2, 26, 26);
                public static readonly Rect Label = new Rect(Box.x + 30, Box.y + 5, HudSelfSpec.HideStats.LabelW, 16);
            }

            // Frida P-char-skills.tw.log e.sqip (20, 509) 460 × 310: cây ScrollPane 218 × 310 (sqfb 190 = 0,72 · …), cột phải 237
            // (sqik(460, true): 460 − 218 − 5), nhãn điểm cao 25, chi tiết ScrollPane (243, 534) 237 × 285, chữ v.sqco (257, 548) 209 × 257.
            public static class Skills
            {
                public static readonly Rect Tree = new Rect(20, 374, 218, 310);
                public static readonly Rect View = new Rect(34, 388, 190, 282);
                public static readonly Rect Points = new Rect(243, 374, 237, 25);
                public static readonly Rect Detail = new Rect(243, 399, 237, 285);
                public static readonly Rect Text = new Rect(257, 413, 209, 257);
                /// <summary>Lời nhắc "Chọn kỹ năng…": cao hơn tâm khung chi tiết 9,25 như bản ngang (Skills.Hint so với Skills.Detail); chưa đọc sqcn.</summary>
                public static readonly Rect Hint = new Rect(Detail.x, Detail.y + Detail.height / 2 - 9.25f - 11, Detail.width, 22);
                /// <summary>Nút Nâng cấp dùng chung sqca.G (sqff) với Sắp xếp (docs/app/checklist/09-skill-tab-layout.md): cùng chỗ Bag.SortButton.</summary>
                public static readonly Rect Upgrade = Bag.SortButton;
            }
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        public static class Skills
        {
            public const float TreeW = HudSkillTabSpec.ViewW + 2 * Bag.Inset;
            public static readonly Rect Tree = new Rect(Bag.PaneBatchX * Grid.Shrink - BoxX, HudStageSpec.Height - (Bag.PaneBatchY + Bag.PaneH) * Grid.Shrink - BoxY,
                TreeW * Grid.Shrink, Bag.PaneH * Grid.Shrink);
            public static readonly Rect Detail = new Rect(537, 98.5f, 308, 323.5f);
            public const float TextSize = 16;
            public static readonly Rect Points = new Rect(536, 76, 200, 20);
            public static readonly Rect Hint = new Rect(540, 240, 302, 22);
        }
    }
}
