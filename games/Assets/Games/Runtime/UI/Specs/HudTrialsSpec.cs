using System.Collections.Generic;
using System.Globalization;
using Games.Core.Text;
using Games.Core.Trials;
using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Cửa sổ Thập Nhị Ải (game-server/docs/rules/trials.md) [project đặt]: tháp và lượt leo đang chạy; màn ngang hai cột, màn dọc tháp ở trên.
    /// Toạ độ tính từ góc khung; các ô trong một hàng tính từ góc hàng.
    /// </summary>
    public static class HudTrialsSpec
    {
        const float PadX = HudPortraitDialogSpec.PadX, PadTop = HudPortraitDialogSpec.PadTop, PadBottom = HudPortraitDialogSpec.PadBottom;

        public sealed class Layout
        {
            public float W, H;
            public Rect Gates, Run;

            public static Layout Now => StageMode.Portrait ? Portrait : Landscape;

            internal static readonly Layout Landscape = new Layout
            {
                W = 884, H = 456,
                Gates = new Rect(PadX, PadTop + 6, 476, 378), Run = new Rect(PadX + 488, PadTop + 6, 356, 378),
            };

            internal static readonly Layout Portrait = new Layout
            {
                W = 480, H = PadTop + 4 + 324 + 10 + 378 + PadBottom,
                Gates = new Rect(PadX, PadTop + 4, 440, 324), Run = new Rect(PadX, PadTop + 4 + 324 + 10, 440, 378),
            };
        }

        public const float NameSize = 15, SmallSize = 12, BodySize = 13, HeadSize = 16;

        /// <summary>Viên phải ăn: cỡ, bước, rộng chữ Đỡ / Phản.</summary>
        public const float GemSize = 24, GemStep = 25, TagW = 34;

        /// <summary>
        /// Tháp (design/ui-art/tower6): cả 12 tầng nằm gọn trong khung, mỗi tầng một ảnh cắt ngang từ một tranh. Số có chữ Art là điểm của tranh, đổi
        /// sang đơn vị khung bằng <see cref="Zoom"/>.
        /// </summary>
        public static class Tower
        {
            public const int Floors = 12;
            public const string Sky = "ui/tower/sky", Base = "ui/tower/base", Edge = "ui/tower/edge", Lock = "unclassified/lock";
            public static readonly Vector4 EdgeSlice = new Vector4(9, 9, 9, 9);
            public static string Picture(int n) => "ui/tower/floor_" + n;

            /// <summary>Cao trên rộng của ảnh trời; mặt cỏ cách đáy khung; khe trên nóc.</summary>
            public const float SkyRatio = 814f / 973, GroundUp = 24, TopPad = 7;

            const float ArtW = 1296, ArtBase = 1237, ArtEnd = 1280, ArtTop = 0, ArtLap = 32, EaveLow = 583, EaveStep = 28.45f;
            static readonly float[] Cut = { ArtBase, 1137, 1047, 945, 848, 752, 650, 549, 448, 351, 249, 151, ArtTop };

            public static float Zoom(float h) => (h - GroundUp - TopPad) / (ArtEnd - ArtTop);
            static float Y(float art, float h) => TopPad + (art - ArtTop) * Zoom(h);

            /// <summary>Ô của ảnh tầng thứ n (từ 1) trong khung w × h; 0: bệ. Ảnh tầng 2 trở lên thò xuống sau mái tầng dưới.</summary>
            public static Rect Row(int n, float w, float h)
            {
                float k = Zoom(h), top = n == 0 ? ArtBase : Cut[n], end = n == 0 ? ArtEnd : Cut[n - 1] + (n > 1 ? ArtLap : 0);
                return new Rect((w - ArtW * k) / 2, Y(top, h), ArtW * k, (end - top) * k);
            }

            /// <summary>Hàng của tầng: dải sáng, bảng số, quà và nút "?"; các hàng cao bằng nhau.</summary>
            public static Rect Tap(int n, float w, float h)
            {
                float step = (ArtBase - Cut[Floors - 1]) / (Floors - 1) * Zoom(h);
                return new Rect(0, Y(ArtBase, h) - n * step, w, step);
            }

            /// <summary>Đầu mái tầng thứ n cách giữa tháp.</summary>
            public static float Eave(float n, float h) => (EaveLow - (n - 1) * EaveStep) * Zoom(h);

            /// <summary>Bảng "Tầng n" bên trái: rộng, khe tới mái, chừa trên dưới, viền.</summary>
            public const float TagW = 60, TagGap = 5, TagPad = 2.5f, TagEdge = 1.5f, TagSize = 13;

            /// <summary>Bên phải: ô quà đã trúng, ổ khoá và chữ của tầng chưa mở.</summary>
            public const float Gift = 25, SideGap = 5, LockW = 13, LockH = 16, SoonW = 56;

            /// <summary>Nút "?" sát mép phải: đường kính, cách mép, bề ngang vùng chạm; nút Hướng dẫn ở góc trên trái.</summary>
            public const float HelpSize = 23, HelpRight = 4, HelpHitW = 38;
            public const string HelpPic = "ui/btn_help";
            public static readonly Rect Guide = new Rect(4, 4, 93, 27);

            /// <summary>Tầng chưa mở ám xanh tối; dải sáng sau tầng đang tới; màu bảng số theo trạng thái.</summary>
            public static readonly Color Closed = UiColor.Of(0x8194bd), Glow = new Color(1, 0.86f, 0.3f, 0.75f);
            public static readonly Color TagEdgeInk = UiColor.Of(0xf4f8ff), Passed = UiColor.Of(0x3a9a44), Next = UiColor.Of(0xe8901a), Ahead = UiColor.Of(0x34508c), Shut = UiColor.Of(0x5b6784);
        }

        /// <summary>Phần lượt leo: tiêu đề, thanh máu, tiêu đề các ô, ba ô, dòng thẻ trên tay, hàng nút.</summary>
        public const float StatusH = 22, BarY = 26, BarH = 18, HeadY = 52, HeadH = 20, TilesY = 76, TileH = 60, TileStep = 65, HandY = 288, HandH = 18;
        /// <summary>Thanh máu: trái tim, chỗ bắt đầu của rãnh, phần đầy cách mép rãnh.</summary>
        public static readonly Rect HeartBox = new Rect(0, 24, 24, 22);
        public const float BarX = 28, BarInset = 3;
        /// <summary>Việc mới hiện ra bấy nhiêu giây mới nhận chạm, để cú bấm đúp của việc trước không trúng.</summary>
        public const float TouchWait = 0.4f;
        public const float ButtonY = 314, ButtonH = 40, ButtonW = 150, TileName = 20;

        /// <summary>Sắp vào tầng kế: ô sứ quân của tầng (hình, chiêu, chiêu làm gì), quà có thể ra, hàng thẻ đang mang.</summary>
        public static class NextFloor
        {
            public const float BossY = 52, BossH = 104, GiftHeadY = 160, GiftHeadH = 18, GiftY = 179, HandY = 257;
            public static readonly Rect Pic = new Rect(6, 6, 88, 92);
            public const float TextX = 102, TextTop = 6, NameH = 21, BlowH = 18, HarmH = 16;
        }

        /// <summary>Hàng thẻ đang mang: ba ô bằng nhau, hình, tên, sao ghi bậc.</summary>
        public static class HandRow
        {
            public const float H = 46, Icon = 32, Pad = 7, NameH = 17, StarSize = 13, StarStep = 14;
        }

        /// <summary>Hình đầu ô việc: cách mép, cỡ; hai ô Nghỉ quân và Liều cao hơn các ô khác.</summary>
        public const float TilePic = 48, TilePicPad = 6, CampH = 80, CampStep = 86, CampPic = 64, CampHandY = 254;
        public const string ChestPic = "unclassified/i-chest-1";

        /// <summary>Lá bài Quân Lệnh (design/ui-art/trial-cards): tranh nằm dưới khung, khung khoét ô cửa; tên trên bảng, tác dụng ở phần giấy. Toạ độ từ góc lá.</summary>
        public static class CardArt
        {
            public const float W = 114, H = 206, MaxGap = 14, NameSize = 13, IconSize = 19;
            public static readonly Rect Window = new Rect(7, 7, 100, 100), Plate = new Rect(9, 106.5f, 96, 21), About = new Rect(11, 130, 92, 66);

            public static string Picture(int id) => "ui/trials/card_" + id;
            /// <summary>Tranh thu nhỏ, cho thẻ đang mang trong trận và bảng Hướng dẫn.</summary>
            public static string Icon(int id) => "ui/trials/icon_" + id;
            public static string Frame(int level) => "ui/trials/frame_" + Mathf.Clamp(level, 1, TrialCards.LevelMax);
            public const string Back = "ui/trials/back";

            /// <summary>Ba sao ghi bậc, giữa mép dưới ô tranh.</summary>
            const float StarSize = 18, StarStep = 19, StarY = 87;
            public static Rect Star(int at) => new Rect((W - 2 * StarStep - StarSize) / 2 + at * StarStep, StarY, StarSize, StarSize);

            /// <summary>Nhãn "Nâng cấp" (xanh lá) hay "Thẻ mới" (xanh lam): tâm ở mép trên lá, cỡ, viền.</summary>
            public const float TagY = 5, TagW = 74, TagH = 20, TagEdge = 1.5f, TagSize = 13;
            public static readonly Color TagEdgeInk = Tower.TagEdgeInk, UpInk = Tower.Passed, NewInk = UiColor.Of(0x2f7fd6);

            /// <summary>Ô của lá thứ <paramref name="at"/>: cả hàng nằm giữa bề ngang <paramref name="w"/>.</summary>
            public static Rect Place(int at, int count, float w)
            {
                float gap = Mathf.Min(MaxGap, (w - 3 * W) / 2);
                return new Rect((w - count * W - (count - 1) * gap) / 2 + at * (W + gap), TilesY, W, H);
            }
        }

        /// <summary>Động tác của lá bài, tính bằng giây: các lá được đưa ra bay lên cách nhau một nhịp, lật mặt rồi bật nhãn; lá được chọn vào giữa, thẻ nâng cấp
        /// lật sang bậc mới, sao mới đóng xuống.</summary>
        public static class CardMove
        {
            public const float DealStep = 0.13f, Rise = 0.24f, RiseFrom = 46, Flip = 0.3f, TagTime = 0.18f;
            public const float Gather = 0.28f, TakenZoom = 1.08f, StampTime = 0.22f, StampZoom = 2.4f, StarBeat = 0.22f, StarSpeed = 3.2f;
            public const string TurnSound = "card_turn";
            /// <summary>Dòng chữ dưới lá đã chọn.</summary>
            public const float WordsY = 298;

            public static float DealAt(int card) => card * DealStep;
            public static float DealLength(int cards) => DealAt(cards - 1) + Rise + Flip + TagTime;
            public static float TakeLength(bool upgrade) => upgrade ? 1.7f : 1.15f;

            /// <summary>Từ 0 lên 1, quá đà một chút rồi về.</summary>
            public static float Spring(float t)
            {
                t = Mathf.Clamp01(t);
                return t * (1 + 0.6f * Mathf.Sin(t * Mathf.PI));
            }
        }

        /// <summary>Quay nâng thẻ: vệt sáng nhảy bấy nhiêu bước qua các lá, bước đầu và bước cuối dài bấy nhiêu giây; lá không sáng mờ đi; trúng thì lá
        /// lật sang bậc mới, trượt thì lá lắc nhẹ. Dòng kết quả nằm dưới hàng lá.</summary>
        public static class Spin
        {
            public const int Steps = 13;
            public const float First = 0.08f, Last = 0.34f, Dim = 0.45f, LitZoom = 1.05f, ShakeTime = 0.35f, ShakeBy = 4;
            public const float ResultSize = 17, ResultH = 26;

            /// <summary>Bước <paramref name="step"/> (từ 0) kéo dài bấy nhiêu giây.</summary>
            public static float Hold(int step) => Mathf.Lerp(First, Last, step / (float)(Steps - 1) * step / (Steps - 1));

            /// <summary>Bước đang chạy ở giây <paramref name="age"/>; <see cref="Steps"/>: đã dừng.</summary>
            public static int StepAt(float age)
            {
                int step = 0;
                while (step < Steps && (age -= Hold(step)) >= 0) step++;
                return step;
            }

            /// <summary>Lá sáng ở bước <paramref name="step"/>, để bước cuối dừng đúng lá <paramref name="target"/>; −1: tắt (chỉ có một lá thì nhấp nháy).</summary>
            public static int Lit(int step, int count, int target)
            {
                int left = Steps - 1 - Mathf.Min(step, Steps - 1);
                if (count == 1) return left % 2 == 0 ? 0 : -1;
                return ((target - left) % count + count) % count;
            }
        }

        /// <summary>Còn dưới bấy nhiêu giây tới 0:00 thì nhắc trước khi trả Kim; ở 0:00 thì cách bấy nhiêu giây hỏi lại server một lần.</summary>
        public const int LateSeconds = 900, AskAgain = 5;
        /// <summary>Đồng hồ ở góc trên phải; danh sách quà: cao (lúc hết lượt, lúc chưa leo), ô món, bước, lề hàng, khe giữa hai hàng, cột chữ, dòng tỉ lệ dưới ô.</summary>
        public const float TimeW = 130, GiftsH = 230, GiftsStartH = 206, GiftCell = 44, GiftStep = 48, GiftPad = 7, GiftGap = 5, GiftX = 70, GiftBarW = 16, ShareH = 14;

        /// <summary>Phải ăn gì để Đỡ chiêu này.</summary>
        public static string NeedGuard(TrialBlow b) => b.Guard switch
        {
            TrialGem.Zone => L.F("trials.window.need_zone", ("n", b.GuardNeed)),
            TrialGem.Half => L.F("trials.window.need_half_guard", ("n", b.GuardNeed)),
            _ => L.F("trials.window.need_guard", ("n", b.GuardNeed)),
        };

        public static string NeedCounter(TrialBlow b) => b.Counter switch
        {
            TrialGem.Bricks => L.F("trials.window.need_bricks", ("n", b.CounterNeed)),
            TrialGem.Outside => L.F("trials.window.need_half_counter", ("n", b.CounterNeed)),
            _ => L.F("trials.window.need_counter", ("n", b.CounterNeed)),
        };

        /// <summary>Bề ngang chữ Đỡ / Phản và viên phải ăn ở đầu hàng.</summary>
        public const float GemsLabelW = 110;

        /// <summary>Bảng đè lên cửa sổ: nút "?" của một tầng và Hướng dẫn. Một danh sách cuộn; số tính theo đơn vị khung.</summary>
        public static class Guide
        {
            public static readonly Vector2 Landscape = new Vector2(620, 452), Portrait = new Vector2(464, 640);
            public static readonly Color Shade = new Color(0, 0, 0, 0.45f);
            public static readonly Rect BossPic = new Rect(10, 5, 80, 80);
            public const float BossH = 90, BarW = 14, Pad = 7, Gap = 6, HeadH = 24, FactH = 18, LineH = 18, TextGap = 4, TextSize = 13, Spacing = 1.1f, CardIcon = 32;
        }

        public static string BlowName(int n, string name) => L.F("trials.window.blow_tab", ("n", n), ("name", name));
        public static string Harm(int turns, int percent) => L.F("trials.floor.harm", ("n", turns), ("percent", percent));
        public static string Named(string name, string about) => L.F("trials.guide.named", ("name", name), ("about", about));

        /// <summary>Hai nút của câu hỏi đánh tiếp.</summary>
        public const float PayW = 194, EndW = 144;

        public static readonly Color GuardInk = UiColor.Of(0x1f6fd0), CounterInk = UiColor.Of(0xc8620a), DoneInk = UiColor.Of(0x2f8f3a), BadInk = UiColor.Of(0xc0392b);

        public static string Title => L.T("trials.window.title");
        public static string Gate(int n) => L.F("trials.window.gate", ("n", n));

        /// <summary>Số lượt tụ chiêu của cả tháp: một số, hay từ ít tới nhiều khi các tầng khác nhau.</summary>
        public static string Turns(IReadOnlyList<TrialGate> gates)
        {
            int min = int.MaxValue, max = 0;
            foreach (TrialGate g in gates) (min, max) = (Mathf.Min(min, g.Turns), Mathf.Max(max, g.Turns));
            return min >= max ? max.ToString() : L.F("trials.window.range", ("min", min), ("max", max));
        }
        public static string Passed => L.T("trials.window.passed");
        public static string Health(int percent) => L.F("trials.window.health", ("percent", percent));
        public static string MobHealth(int percent) => L.F("trials.window.mob_health", ("percent", percent));
        public static string Item(string name, uint n) => L.F("trials.window.item", ("name", name), ("n", n));
        public static string Range(int min, uint max) => L.F("trials.window.range", ("min", min), ("max", max));
        public static string Share(int permyriad) => L.F("trials.window.share", ("percent", (permyriad / 100m).ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',')));
        public static string Hand(string cards) => L.F("trials.window.hand", ("cards", cards));
        public static string NextHarm(TrialGate g)
        {
            int min = 100, max = 0;
            foreach (TrialBlow b in g.Blows) (min, max) = (Mathf.Min(min, b.Percent), Mathf.Max(max, b.Percent));
            return L.F("trials.window.next_harm", ("n", g.Turns), ("percent", min >= max ? max.ToString() : Range(min, (uint)max)));
        }
        public static string Enter(int gate) => L.F("trials.window.enter", ("n", gate));
    }
}
