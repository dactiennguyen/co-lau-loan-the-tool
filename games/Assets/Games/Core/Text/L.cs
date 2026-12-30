using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Games.Core.Text
{
    /// <summary>
    /// Bảng chữ đang dùng: mọi chữ người chơi thấy lấy qua <see cref="T"/> / <see cref="F"/> với khoá theo tính năng
    /// (<c>smith.window.upgrade_word</c>, games/README.md mục "Chữ hiển thị"). Ngoại lệ duy nhất của luật "không static đọc/ghi"
    /// (docs/remake/unity-refactor.md mục F): đặt một lần lúc khởi động (<c>Runtime/App/TextLoader</c>), sau đó chỉ đọc.
    /// Chưa ai gọi <see cref="Use"/> (Editor, UiMock, test EditMode, <c>dotnet test</c>) thì tự đọc bản <c>vi.json</c> trên đĩa
    /// (<see cref="DevFile"/>), để test và công cụ thấy đúng chữ.
    /// </summary>
    public static class L
    {
        /// <summary>Đường dẫn bảng gốc tính từ gốc project Unity (<c>games/</c>).</summary>
        public const string DevFile = "Assets/Games/Resources/i18n/vi.json";

        static TextTable? _table, _fallback;

        /// <summary>Đặt bảng chữ; <paramref name="fallback"/> (bảng <c>vi</c>) dùng khi <paramref name="table"/> thiếu khoá.</summary>
        public static void Use(TextTable table, TextTable? fallback = null)
        {
            _fallback = fallback ?? table;
            _table = table;
        }

        /// <summary>Chữ của khoá; thiếu thì lùi về bảng <c>vi</c>, vẫn thiếu thì trả chính khoá (dễ thấy trên màn).</summary>
        public static string T(string key)
        {
            TextTable table = _table ?? (_table = Fallback);
            if (table.TryGet(key, out string text)) return text;
            if (_fallback != null && _fallback != table && _fallback.TryGet(key, out text)) return text;
            return key;
        }

        /// <summary>
        /// Chữ có tham số tên: <c>L.F("smith.error.grid_full", ("max", 9))</c> với "Tối đa {max} viên đá". <c>{tên:định dạng}</c> định dạng
        /// như chuỗi <c>$"…"</c> (văn hoá hiện tại); <c>{{</c>, <c>}}</c> là dấu ngoặc; tên không có trong tham số giữ nguyên.
        /// </summary>
        public static string F(string key, params (string Name, object? Value)[] args) => Format(T(key), args);

        /// <summary>Thay tham số tên trong <paramref name="template"/> (xem <see cref="F"/>).</summary>
        public static string Format(string template, params (string Name, object? Value)[] args)
        {
            if (template.IndexOf('{') < 0 && template.IndexOf('}') < 0) return template;
            var sb = new StringBuilder(template.Length + 16);
            int i = 0;
            while (i < template.Length)
            {
                char c = template[i];
                if ((c == '{' || c == '}') && i + 1 < template.Length && template[i + 1] == c)
                {
                    sb.Append(c);
                    i += 2;
                    continue;
                }
                int close = c == '{' ? template.IndexOf('}', i + 1) : -1;
                if (close < 0)
                {
                    sb.Append(c);
                    i++;
                    continue;
                }
                string body = template.Substring(i + 1, close - i - 1);
                int colon = body.IndexOf(':');
                string name = colon < 0 ? body : body.Substring(0, colon);
                string? format = colon < 0 ? null : body.Substring(colon + 1);
                if (TryArg(args, name, out object? value)) sb.Append(Text(value, format));
                else sb.Append(template, i, close - i + 1);
                i = close + 1;
            }
            return sb.ToString();
        }

        /// <summary>Tên các tham số <c>{tên}</c> / <c>{tên:định dạng}</c> trong một câu (test so placeholder giữa các ngôn ngữ).</summary>
        public static IReadOnlyCollection<string> Placeholders(string template)
        {
            var names = new SortedSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < template.Length; i++)
            {
                char c = template[i];
                if ((c == '{' || c == '}') && i + 1 < template.Length && template[i + 1] == c)
                {
                    i++;
                    continue;
                }
                if (c != '{') continue;
                int close = template.IndexOf('}', i + 1);
                if (close < 0) break;
                string body = template.Substring(i + 1, close - i - 1);
                int colon = body.IndexOf(':');
                names.Add(colon < 0 ? body : body.Substring(0, colon));
                i = close;
            }
            return names;
        }

        static bool TryArg((string Name, object? Value)[] args, string name, out object? value)
        {
            foreach ((string Name, object? Value) a in args)
            {
                if (a.Name != name) continue;
                value = a.Value;
                return true;
            }
            value = null;
            return false;
        }

        // Như $"{x}" / $"{x:N0}": IFormattable theo văn hoá hiện tại, null thành "".
        static string Text(object? value, string? format) =>
            value is IFormattable f ? f.ToString(format, null) : value?.ToString() ?? "";

        static TextTable Fallback => _fallback ?? (_fallback = ReadDevFile());

        static TextTable ReadDevFile()
        {
            try
            {
                string? path = FindDevFile();
                return path != null ? TextTable.Parse(File.ReadAllText(path)) : TextTable.Empty;
            }
            catch (IOException)
            {
                return TextTable.Empty;
            }
            catch (UnauthorizedAccessException)
            {
                return TextTable.Empty;
            }
        }

        // Thư mục làm việc (Unity Editor: gốc project), rồi các thư mục cha của chương trình chạy (dotnet test: bin/… dưới games/dotnet).
        static string? FindDevFile()
        {
            if (File.Exists(DevFile)) return DevFile;
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                string path = Path.Combine(dir.FullName, DevFile);
                if (File.Exists(path)) return path;
            }
            return null;
        }
    }
}
