namespace Games.Core.Map
{
    /// <summary>Việc màn bản đồ phải làm trong một bước đổi cảnh (<see cref="MapSwap"/>).</summary>
    public enum MapSwapStep
    {
        None,
        /// <summary>Bỏ cảnh cũ, ẩn HUD, màn đen (<c>sqiq.e(1)</c>: <c>sqir.s()</c>, <c>p = null</c>).</summary>
        Blank,
        /// <summary>Dựng cảnh mới, hiện HUD (<c>sqiq.m_</c>: <c>p = new sqir</c>, <c>sqir.r()</c>).</summary>
        Show,
    }

    // docs/app/map-swap.md
    /// <summary>
    /// Đổi cảnh bản đồ như game gốc: không mờ dần, không có số thời gian. Gói bản đồ tới thì chỉ ghi yêu cầu (<c>sqiq.d(1)</c>);
    /// tick sau bỏ cảnh cũ và ẩn HUD, màn đen; cảnh mới hiện khi đã dựng xong, ở khung hình sau khung màn đen đầu tiên.
    /// Đổi khu: hộp chờ không giờ từ lúc chọn khu tới lúc server trả lời.
    /// </summary>
    public sealed class MapSwap
    {
        enum Phase
        {
            Idle,
            Requested,
            Blank,
        }

        Phase _phase;
        int _blankFrame;

        /// <summary>Đang chờ server trả lời đổi khu (hộp chờ đang hiện).</summary>
        public bool ZoneWaiting { get; private set; }

        /// <summary>Đã có yêu cầu đổi cảnh mà cảnh mới chưa hiện.</summary>
        public bool Busy => _phase != Phase.Idle;

        /// <summary>Đang ở màn đen.</summary>
        public bool Blanking => _phase == Phase.Blank;

        /// <summary>Có cảnh mới (<c>sqlf.a(sqjh, [[B)</c> → <c>sqiq.d(1)</c>): chỉ ghi lại, cảnh cũ còn chạy tới tick sau.</summary>
        public void Request() => _phase = Phase.Requested;

        /// <summary>
        /// Một tick 40 ms (<c>sqiq.e_</c>): có yêu cầu thì đổi cảnh thay cho tick của cảnh (<see cref="MapSwapStep.Blank"/>).
        /// <paramref name="frame"/> là số khung hình lúc đó.
        /// </summary>
        public MapSwapStep Tick(int frame)
        {
            if (_phase != Phase.Requested) return MapSwapStep.None;
            _phase = Phase.Blank;
            _blankFrame = frame;
            return MapSwapStep.Blank;
        }

        /// <summary>Mỗi khung hình: màn đen đã vẽ ít nhất một khung thì dựng cảnh mới (<see cref="MapSwapStep.Show"/>).</summary>
        public MapSwapStep Frame(int frame)
        {
            if (_phase != Phase.Blank || frame <= _blankFrame) return MapSwapStep.None;
            _phase = Phase.Idle;
            return MapSwapStep.Show;
        }

        /// <summary>Đã gửi đổi khu (<c>sqks.a()</c>: ẩn hộp Khu vực, <c>sqjk.a(Stage)</c>, gói đổi khu).</summary>
        public void ZoneSent() => ZoneWaiting = true;

        /// <summary>Server báo khu mới. Trả true khi đó là trả lời cho lần đổi khu của mình: tắt hộp chờ và đổi cảnh.</summary>
        public bool ZoneArrived()
        {
            if (!ZoneWaiting) return false;
            ZoneWaiting = false;
            Request();
            return true;
        }

        /// <summary>Server từ chối (<c>com.f.sqa.i(String)</c> → <c>sqjk.a()</c>): trả true khi hộp chờ đổi khu phải tắt.</summary>
        public bool Noticed()
        {
            bool was = ZoneWaiting;
            ZoneWaiting = false;
            return was;
        }

        /// <summary>Rời màn hay bỏ bản đồ: không còn gì dở.</summary>
        public void Reset()
        {
            _phase = Phase.Idle;
            ZoneWaiting = false;
        }
    }
}
