using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Arena
{
    /// <summary>
    /// Danh sách của cửa sổ "Trận đang diễn ra" (<c>com.g.m.sqa</c>): các trận theo mã, giờ nhận để tự đếm giây đã đánh (game gốc nhận
    /// <c>0x68</c> mỗi giây; server này chỉ gửi lúc trận mở, đổi số người xem, hết; game-server/docs/rules/arena.md#xem-trận).
    /// </summary>
    public sealed class ArenaMatchList
    {
        readonly List<(ArenaMatch match, long at)> _rows = new List<(ArenaMatch, long)>();

        public int Count => _rows.Count;

        public ArenaMatch this[int i] => _rows[i].match;

        /// <summary>Thay cả danh sách (WatchList) lúc <paramref name="nowMs"/>.</summary>
        public void Set(IReadOnlyList<ArenaMatch> rows, long nowMs)
        {
            _rows.Clear();
            if (rows != null)
                foreach (ArenaMatch m in rows)
                    Put(m, nowMs);
        }

        /// <summary>Thêm hay đổi một trận (WatchMatch loại 0); thứ tự theo mã trận (trận mở trước ở trên).</summary>
        public void Put(ArenaMatch m, long nowMs)
        {
            if (m == null) return;
            int at = IndexOf(m.Id);
            if (at >= 0)
            {
                _rows[at] = (m, nowMs);
                return;
            }
            int i = 0;
            while (i < _rows.Count && _rows[i].match.Id < m.Id) i++;
            _rows.Insert(i, (m, nowMs));
        }

        /// <summary>Bỏ một trận (WatchMatch loại 1); false khi không có.</summary>
        public bool Remove(ulong id)
        {
            int at = IndexOf(id);
            if (at < 0) return false;
            _rows.RemoveAt(at);
            return true;
        }

        public int IndexOf(ulong id)
        {
            for (int i = 0; i < _rows.Count; i++)
                if (_rows[i].match.Id == id)
                    return i;
            return -1;
        }

        /// <summary>Giây đã đánh của dòng <paramref name="i"/> lúc <paramref name="nowMs"/>.</summary>
        public long Seconds(int i, long nowMs) => _rows[i].match.Seconds + Math.Max(0, nowMs - _rows[i].at) / 1000;

        /// <summary>Chữ thời gian của dòng (<c>ld_mark_time</c>): "02:04" như ảnh DT1 <c>ldq-danh-sach-tran</c>; quá 99 phút vẫn ghi phút
        /// [Chưa đo].</summary>
        public static string Clock(long seconds)
        {
            if (seconds < 0) seconds = 0;
            return (seconds / 60).ToString("00", System.Globalization.CultureInfo.InvariantCulture) + ":"
                + (seconds % 60).ToString("00", System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Cửa sổ "Trận đang diễn ra" và bắt đầu xem. Thôi xem đi qua <c>RemoteBattleSession.Surrender</c> (WatchLeave).</summary>
    public interface IArenaWatch
    {
        /// <summary>Danh sách tới (WatchList): true khi server mở cửa sổ (dòng "Danh sách trận đấu" của Lôi Đài Quan), false khi trả lời
        /// Làm mới.</summary>
        event Action<bool, IReadOnlyList<ArenaMatch>>? Listed;
        /// <summary>Một trận mới hay vừa đổi số người xem (WatchMatch loại 0).</summary>
        event Action<ArenaMatch>? Changed;
        /// <summary>Một trận đã hết (WatchMatch loại 1): mã trận.</summary>
        event Action<ulong>? Removed;

        /// <summary>Làm mới (WatchList 0); false khi không gửi được.</summary>
        bool Refresh();
        /// <summary>Đóng cửa sổ (WatchList 1): server thôi gửi WatchMatch.</summary>
        bool Close();
        /// <summary>Xem trận <paramref name="id"/> (WatchStart). Lỗi của server tới bằng Notice; trận tới bằng WatchStart.</summary>
        bool Watch(ulong id);
    }

    /// <summary>Xem trận của chế độ Online (game-server/docs/rules/arena.md#xem-trận): WatchList, WatchStart (C2S 222, 223), WatchList,
    /// WatchMatch (S2C 223, 224). WatchStart (S2C 225) là việc của <c>RemoteBattleSession</c>.</summary>
    public sealed class RemoteArenaWatch : IArenaWatch
    {
        readonly Func<int, byte[], bool> _send;

        public RemoteArenaWatch(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteArenaWatch(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.WatchList, f =>
            {
                (bool open, List<ArenaMatch> rows) = WatchMessages.Listed(f.Payload);
                Listed?.Invoke(open, rows);
            });
            r.On(Opcodes.S2C.WatchMatch, f =>
            {
                (ArenaMatch? m, ulong removed) = WatchMessages.Match(f.Payload);
                if (m != null) Changed?.Invoke(m);
                else Removed?.Invoke(removed);
            });
        }

        public event Action<bool, IReadOnlyList<ArenaMatch>>? Listed;
        public event Action<ArenaMatch>? Changed;
        public event Action<ulong>? Removed;

        public bool Refresh() => _send(Opcodes.C2S.WatchList, WatchMessages.List(WatchMessages.Refresh));

        public bool Close() => _send(Opcodes.C2S.WatchList, WatchMessages.List(WatchMessages.Close));

        public bool Watch(ulong id) => _send(Opcodes.C2S.WatchStart, WatchMessages.Watch(id));
    }
}
