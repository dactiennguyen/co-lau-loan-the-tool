using System;
using Games.Core.Common;

namespace Games.Core.Auth
{
    /// <summary>
    /// Lựa chọn đang có của màn Tạo nhân vật: sáu hàng của <see cref="CharacterOptionSet"/>, bắt đầu ở lựa chọn đầu của mỗi hàng.
    /// Khuôn mặt và kiểu tóc có danh sách riêng cho từng giới tính, nên đổi giới tính thì hai hàng đó về lựa chọn đầu.
    /// </summary>
    public sealed class CharacterDraft
    {
        readonly CharacterOptionSet _options;

        public CharacterDraft(CharacterOptionSet options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public Appearance Look { get; } = new Appearance();

        public int Gender => CharacterOptionSet.GenderOf(Look);

        public int Index(int row) => CharacterOptionSet.Picked(Look, row);

        public int Count(int row) => _options.Count(row, Gender);

        /// <summary>Lựa chọn thứ <paramref name="index"/> của hàng theo giới tính đang chọn.</summary>
        public CharacterChoice Choice(int row, int index) => _options.Get(row, index, Gender);

        public string Value(int row) => Choice(row, Index(row)).name;

        public bool CanStep(int row, int delta) => InRange(row, Index(row) + delta);

        /// <summary>Sang lựa chọn bên cạnh; false ở đầu hay cuối danh sách.</summary>
        public bool Step(int row, int delta) => delta != 0 && Pick(row, Index(row) + delta);

        /// <summary>Chọn thẳng lựa chọn <paramref name="index"/> của hàng; false khi ngoài danh sách hay đang chọn sẵn.</summary>
        public bool Pick(int row, int index)
        {
            if (!InRange(row, index) || index == Index(row)) return false;
            CharacterOptionSet.Pick(Look, row, index);
            if (row == CharacterOptionSet.Gender)
            {
                Look.face = 0;
                Look.hair = 0;
            }
            return true;
        }

        /// <summary>Hàng chưa chọn được gì hợp lệ (bộ lựa chọn thiếu hàng): câu báo; null khi đủ.</summary>
        public string? Check() => _options.Check(Look);

        bool InRange(int row, int index) => row >= 0 && row < CharacterOptionSet.Rows && index >= 0 && index < Count(row);
    }
}
