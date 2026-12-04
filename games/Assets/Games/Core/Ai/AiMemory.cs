using System.Collections.Generic;

namespace Games.Core.Ai
{
    // docs/app/auto-fight-levels.md#học-giá-trị-quân
    /// <summary>
    /// Những gì các trận trước trong phiên đã thấy (Memory của runner_v3): tổng và số viên theo khóa <c>me:&lt;nhân vật&gt;.&lt;loại&gt;</c>
    /// (giá trị của mình), <c>me:&lt;nhân vật&gt;&gt;&lt;quái&gt;.0</c> (sát thương mỗi kiếm của mình theo loại quái) và
    /// <c>&lt;quái&gt;.&lt;loại&gt;</c>. Trận mới với cùng loại quái bắt đầu từ đó thay cho giá trị ban đầu đoán (ví dụ kiếm quái 8).
    /// Một bộ cho cả phiên chạy game (màn trận giữ), gắn vào từng trận bằng <see cref="AutoAi.Meet"/>.
    /// </summary>
    public sealed class AiMemory
    {
        internal readonly Dictionary<string, (double sum, double n)> Seen = new Dictionary<string, (double, double)>();

        /// <summary>Quên mọi điều đã học.</summary>
        public void Forget()
        {
            lock (Seen) Seen.Clear();
        }
    }
}
