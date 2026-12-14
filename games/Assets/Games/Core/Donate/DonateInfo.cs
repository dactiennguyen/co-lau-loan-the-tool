using System;
using Games.Core.Net;

namespace Games.Core.Donate
{
    /// <summary>Thông tin chuyển khoản của tài khoản đang chơi (S2C 262 DonateInfo), số tiền là đồng.</summary>
    public sealed class DonateInfo
    {
        public string Bank = "", Bin = "", AccountNumber = "", AccountName = "", Memo = "";
        public long Min, Step, Max;
        public long[] Presets = Array.Empty<long>();

        /// <summary>Đọc DonateInfo; null khi donate đang đóng (<c>u8 0</c>). Byte thêm phía sau (server mới hơn) bỏ qua.</summary>
        public static DonateInfo? Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            if (r.U8() == 0) return null;
            var info = new DonateInfo
            {
                Bank = r.Str(), Bin = r.Str(), AccountNumber = r.Str(), AccountName = r.Str(), Memo = r.Str(),
                Min = (long)r.U64(), Step = (long)r.U64(), Max = (long)r.U64(),
            };
            info.Presets = new long[r.U8()];
            for (int i = 0; i < info.Presets.Length; i++) info.Presets[i] = (long)r.U64();
            return info;
        }

        /// <summary>Mức chọn sẵn khi mở cửa sổ: mức gợi ý đầu, không có thì mức tối thiểu.</summary>
        public long First => Presets.Length > 0 ? Presets[0] : Min;

        /// <summary>Số tiền tự nhập dùng được: trong khoảng tối thiểu và tối đa, đúng bước (như ô nhập trên web).</summary>
        public bool Accepts(long amount) => amount >= Min && amount <= Max && (Step <= 0 || amount % Step == 0);

        /// <summary>Đọc ô tự nhập: bỏ qua dấu chấm, phẩy, khoảng trắng ("50.000"); −1 khi không có số hay quá lớn.</summary>
        public static long Parse(string? text)
        {
            long v = -1;
            foreach (char c in text ?? "")
            {
                if (c < '0' || c > '9') continue;
                v = Math.Max(v, 0) * 10 + (c - '0');
                if (v > 999_999_999_999) return -1;
            }
            return v;
        }
    }
}
