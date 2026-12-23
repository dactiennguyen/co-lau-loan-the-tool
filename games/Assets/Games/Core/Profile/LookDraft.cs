using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;

namespace Games.Core.Profile
{
    /// <summary>
    /// Ngoại hình đang chọn trong cửa sổ Ngoại hình: bốn hàng như game gốc 1.2.1 (<c>com.g.r.sqa</c>: Kiểu tóc, Màu tóc, Khuôn mặt, Màu da),
    /// lựa chọn lấy từ bộ của màn tạo nhân vật. Giới tính và hệ giữ như nhân vật đang có (gói không gửi hai thứ này).
    /// </summary>
    public sealed class LookDraft
    {
        public static readonly IReadOnlyList<int> Rows =
            new[] { CharacterOptionSet.Hair, CharacterOptionSet.HairColor, CharacterOptionSet.Face, CharacterOptionSet.Skin };

        readonly CharacterOptionSet _options;

        public LookDraft(Appearance original, CharacterOptionSet options)
        {
            Original = (original ?? throw new ArgumentNullException(nameof(original))).Clone();
            _options = options ?? throw new ArgumentNullException(nameof(options));
            Current = Original.Clone();
        }

        /// <summary>Ngoại hình nhân vật đang có (nút Mặc định quay về đây).</summary>
        public Appearance Original { get; private set; }

        public Appearance Current { get; private set; }

        public int Gender => CharacterOptionSet.GenderOf(Original);

        public int Index(int row) => CharacterOptionSet.Picked(Current, row);

        public int Count(int row) => _options.Count(row, Gender);

        public string Value(int row) => _options.Get(row, Index(row), Gender).name;

        public bool CanStep(int row, int delta)
        {
            int next = Index(row) + delta;
            return IsRow(row) && next >= 0 && next < Count(row);
        }

        /// <summary>Sang lựa chọn bên cạnh; false ở đầu/cuối danh sách hay hàng không đổi được (giới tính, hệ).</summary>
        public bool Step(int row, int delta)
        {
            if (!CanStep(row, delta)) return false;
            CharacterOptionSet.Pick(Current, row, Index(row) + delta);
            return true;
        }

        /// <summary>Chọn thẳng lựa chọn <paramref name="index"/> của hàng (ô màu); false khi ngoài danh sách hay đang chọn sẵn.</summary>
        public bool Pick(int row, int index)
        {
            if (!IsRow(row) || index < 0 || index >= Count(row) || index == Index(row)) return false;
            CharacterOptionSet.Pick(Current, row, index);
            return true;
        }

        /// <summary>Lựa chọn thứ <paramref name="index"/> của hàng theo giới tính nhân vật.</summary>
        public CharacterChoice Choice(int row, int index) => _options.Get(row, index, Gender);

        /// <summary>Số của lựa chọn đang lưu trên server ở hàng này.</summary>
        public int SavedIndex(int row) => CharacterOptionSet.Picked(Original, row);

        /// <summary>Khác ngoại hình đang có ở ít nhất một hàng.</summary>
        public bool Changed
        {
            get
            {
                foreach (int row in Rows)
                    if (CharacterOptionSet.Picked(Current, row) != CharacterOptionSet.Picked(Original, row)) return true;
                return false;
            }
        }

        /// <summary>Mặc định: về ngoại hình đang có.</summary>
        public void Reset() => Current = Original.Clone();

        /// <summary>Server đã đổi (hay nhân vật đổi ngoại hình ở nơi khác): lấy làm gốc mới, bỏ phần đang chọn.</summary>
        public void Rebase(Appearance original)
        {
            Original = (original ?? throw new ArgumentNullException(nameof(original))).Clone();
            Reset();
        }

        static bool IsRow(int row)
        {
            foreach (int r in Rows)
                if (r == row) return true;
            return false;
        }
    }
}
