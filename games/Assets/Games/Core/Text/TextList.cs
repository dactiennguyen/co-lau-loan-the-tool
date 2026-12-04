using System.Collections;
using System.Collections.Generic;

namespace Games.Core.Text
{
    /// <summary>
    /// Bảng chữ hằng theo khoá (thay <c>new string[] { "Thường", "Hiếm" }</c>): giữ khoá, đọc chữ qua <see cref="L.T"/> mỗi lần lấy
    /// phần tử, nên đổi bảng chữ là bảng này theo, kể cả khi nó nằm trong trường <c>static readonly</c>.
    /// </summary>
    public sealed class TextList : IReadOnlyList<string>
    {
        readonly string[] _keys;

        public TextList(params string[] keys) => _keys = keys;

        public string this[int index] => L.T(_keys[index]);

        public int Count => _keys.Length;

        public IEnumerator<string> GetEnumerator()
        {
            foreach (string key in _keys) yield return L.T(key);
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>Như <see cref="TextList"/> cho bảng số → chữ (loại vật phẩm…): <c>new TextMap { { 0, "item.type.hat" } }</c>.</summary>
    public sealed class TextMap : IReadOnlyDictionary<int, string>
    {
        readonly Dictionary<int, string> _keys = new Dictionary<int, string>();

        public void Add(int id, string key) => _keys.Add(id, key);

        public string this[int id] => L.T(_keys[id]);

        public IEnumerable<int> Keys => _keys.Keys;

        public IEnumerable<string> Values
        {
            get
            {
                foreach (string key in _keys.Values) yield return L.T(key);
            }
        }

        public int Count => _keys.Count;

        public bool ContainsKey(int id) => _keys.ContainsKey(id);

        public bool TryGetValue(int id, out string value)
        {
            if (_keys.TryGetValue(id, out string? key))
            {
                value = L.T(key);
                return true;
            }
            value = "";
            return false;
        }

        public IEnumerator<KeyValuePair<int, string>> GetEnumerator()
        {
            foreach (KeyValuePair<int, string> e in _keys) yield return new KeyValuePair<int, string>(e.Key, L.T(e.Value));
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
