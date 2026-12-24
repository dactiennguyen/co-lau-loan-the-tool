using Games.Core.Donate;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Phần lõi của cửa sổ Nạp Kim: gói hỏi, số tiền, mã VietQR và mã QR (docs/app/hud-windows.md#nút-nạp-kim).</summary>
    public class DonateQrTests
    {
        [Test]
        public void Asks_only_a_server_that_showed_the_button()
        {
            var router = new PacketRouter();
            int sent = 0;
            var donate = new RemoteDonate(router, (op, body) =>
            {
                Assert.AreEqual(Opcodes.C2S.DonateInfo, op);
                Assert.AreEqual(0, body.Length);
                sent++;
                return true;
            });
            Assert.IsFalse(donate.Ask(), "server cũ ngắt kết nối khi gặp gói lạ");
            Assert.AreEqual(0, sent);
            router.Dispatch(new Frame(Opcodes.S2C.DonateButton, new byte[] { 1 }));
            Assert.IsTrue(donate.Ask());
            Assert.AreEqual(1, sent);
            int closed = 0;
            donate.InfoArrived += info => { if (info == null) closed++; };
            router.Dispatch(new Frame(Opcodes.S2C.DonateInfo, new byte[] { 0 }));
            Assert.AreEqual(1, closed);
        }

        [Test]
        public void Amounts_follow_min_max_and_step()
        {
            var info = new DonateInfo { Min = 10_000, Step = 1_000, Max = 1_000_000 };
            Assert.AreEqual(10_000, info.First, "không có mức gợi ý: mức tối thiểu");
            info.Presets = new long[] { 20_000, 50_000 };
            Assert.AreEqual(20_000, info.First);
            Assert.IsTrue(info.Accepts(10_000));
            Assert.IsTrue(info.Accepts(1_000_000));
            Assert.IsFalse(info.Accepts(9_000));
            Assert.IsFalse(info.Accepts(1_001_000));
            Assert.IsFalse(info.Accepts(10_500), "sai bước");
            Assert.AreEqual(50_000, DonateInfo.Parse("50.000"));
            Assert.AreEqual(-1, DonateInfo.Parse(""));
            Assert.AreEqual(-1, DonateInfo.Parse("-"));
            Assert.AreEqual(-1, DonateInfo.Parse("99999999999999999999"), "quá lớn");
        }

        [Test]
        public void Viet_qr_payload_matches_the_standard()
        {
            Assert.AreEqual(0x29B1, VietQr.Crc("123456789"), "giá trị kiểm của CRC-16/CCITT-FALSE");
            // Ví dụ trong tài liệu VietQR của NAPAS.
            Assert.AreEqual(0x2E2E, VietQr.Crc("00020101021238570010A00000072701270006970403011300110123456780208QRIBFTTA530370454061800005802VN62340107NPS68690819thanh toan don hang6304"));
            Assert.AreEqual("00020101021238540010A00000072701240006970422011001234567890208QRIBFTTA53037045405500005802VN62180814TNSQ tester_01630451A3",
                VietQr.Payload("970422", "0123456789", 50_000, "TNSQ tester_01"));
            Assert.AreEqual("Ung ho Dao Huu", VietQr.Plain("Ủng hộ Đạo Hữu"));
            Assert.IsNull(VietQr.Payload("970422", "0123456789", 50_000, new string('x', 100)), "trường quá 99 ký tự");
        }

        /// <summary>Cỡ 1 mức M của "HELLO": ma trận đã đọc lại được bằng bộ đọc QR của macOS (CIDetector, 14/12).</summary>
        [Test]
        public void Qr_code_is_the_known_matrix()
        {
            QrCode qr = QrCode.Make("HELLO");
            Assert.AreEqual(21, qr.Size);
            var rows = new string[qr.Size];
            for (int y = 0; y < qr.Size; y++)
                for (int x = 0; x < qr.Size; x++) rows[y] += qr[x, y] ? '#' : '.';
            CollectionAssert.AreEqual(Hello, rows);
        }

        [Test]
        public void Qr_code_grows_with_the_text_up_to_version_10()
        {
            Assert.AreEqual(45, QrCode.Make(VietQr.Payload("970422", "0123456789", 50_000, "TNSQ tester_01")).Size);
            Assert.AreEqual(57, QrCode.Make(new string('x', 213)).Size);
            Assert.IsNull(QrCode.Make(new string('x', 214)));
        }

        static readonly string[] Hello =
        {
            "#######.#..#..#######",
            "#.....#.####..#.....#",
            "#.###.#...#.#.#.###.#",
            "#.###.#.#.#.#.#.###.#",
            "#.###.#....#..#.###.#",
            "#.....#....##.#.....#",
            "#######.#.#.#.#######",
            "........#..##........",
            "#.##.###.#.##.#..#.##",
            ".##.##.#.######..##..",
            "#...#.#..#.#.......##",
            "#.##...#...#..####.#.",
            ".#.######...#..#..#.#",
            "........####..#...#.#",
            "#######.#..##..#.....",
            "#.....#.#.#....#####.",
            "#.###.#.....######.##",
            "#.###.#.#.##..#.####.",
            "#.###.#.##..#.##..#..",
            "#.....#...#..#.##...#",
            "#######.#.#..#.#.....",
        };
    }
}
