using System.Collections.Generic;

namespace Games.Core.Players
{
    public sealed class PlayerRoster
    {
        readonly List<MapPlayer> _list = new List<MapPlayer>();

        public IReadOnlyList<MapPlayer> List => _list;

        public void Apply(List<MapPlayer> entered, List<int> left)
        {
            foreach (int id in left) _list.RemoveAll(p => p.Id == id);
            foreach (MapPlayer p in entered)
            {
                int i = _list.FindIndex(o => o.Id == p.Id);
                if (i >= 0) _list[i] = p;
                else _list.Add(p);
            }
        }

        /// <summary>Người có mã <paramref name="id"/>; null khi không có. Vòng lặp thường, không lambda (gọi mỗi khung hình).</summary>
        public MapPlayer? Find(int id)
        {
            foreach (MapPlayer p in _list)
                if (p.Id == id) return p;
            return null;
        }
    }
}
