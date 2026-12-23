using Games.Core.Text;

namespace Games.Core.Common
{
    /// <summary>
    /// Hộp bận của cửa sổ Pháp sư khi bấm Bắt đầu / Kết hợp, chung cho Thợ rèn (<c>com.g.e.sqjf</c>) và Chế tạo (<c>sqad</c>):
    /// "Đang " + chữ thường của tiêu đề + "..." (<c>sqjf.f()</c> = <c>sqaz.a(tiêu đề, "Nâng cấp")</c>).
    /// </summary>
    public static class BenchBusySpec
    {
        public static string Prefix => L.T("smith.busy.prefix");
        public const string Suffix = "...";

        /// <summary>Hộp bận tự đóng sau 60 s không trả lời (<c>com.f.sqa.a(String, F)</c> → <c>sqav.a(Stage, chữ, 60f)</c>).</summary>
        public const float Timeout = 60f;
    }
}
