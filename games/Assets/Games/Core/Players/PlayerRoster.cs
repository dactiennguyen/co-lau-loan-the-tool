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

        public MapPlayer Find(int id) => _list.Find(p => p.Id == id);
    }
}
