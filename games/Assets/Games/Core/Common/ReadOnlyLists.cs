using System.Collections.Generic;

namespace Games.Core.Common
{
    /// <summary>Hàm cho bảng hằng <see cref="IReadOnlyList{T}"/> (thay cho <c>Array.IndexOf</c> khi bảng không còn là mảng).</summary>
    public static class ReadOnlyLists
    {
        /// <summary>Chỗ đầu tiên của <paramref name="value"/>, −1 khi không có; so như <c>Array.IndexOf</c> (<see cref="EqualityComparer{T}.Default"/>).</summary>
        public static int IndexOf<T>(this IReadOnlyList<T> list, T value)
        {
            EqualityComparer<T> eq = EqualityComparer<T>.Default;
            for (int i = 0; i < list.Count; i++)
                if (eq.Equals(list[i], value)) return i;
            return -1;
        }

        /// <summary>Mảng mới chép từ bảng (thay cho <c>(T[])bảng.Clone()</c>): người nhận sửa được mà không đụng bảng.</summary>
        public static T[] Copy<T>(this IReadOnlyList<T> list)
        {
            var copy = new T[list.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = list[i];
            return copy;
        }

        /// <summary>Chép <paramref name="length"/> phần tử đầu vào <paramref name="target"/> (thay cho <c>Array.Copy(bảng, target, length)</c>).</summary>
        public static void CopyTo<T>(this IReadOnlyList<T> list, T[] target, int length)
        {
            for (int i = 0; i < length; i++) target[i] = list[i];
        }
    }
}
