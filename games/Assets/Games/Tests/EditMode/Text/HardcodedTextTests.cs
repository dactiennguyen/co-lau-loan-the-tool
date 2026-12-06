using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Test chặn của i18n (docs/remake/unity-refactor.md mục F, bước 5): chuỗi có dấu tiếng Việt viết thẳng trong <c>Core/</c>,
    /// <c>Runtime/</c> là đỏ; chữ hiển thị phải qua <c>L.T</c>/<c>L.F</c> (<c>Resources/i18n/vi.json</c>), chữ so với chữ server
    /// nằm trong <c>Core/Text/ServerTextSpec.cs</c>. Không tính: comment, ký tự đơn (<c>'đ'</c>), đối số của lời gọi log
    /// (<c>Debug.Log*</c>, <c>CrashReports.Log</c>…) và của <c>[Tooltip]</c>/<c>[Header]</c> (chỉ Inspector thấy). Lời của ngoại lệ chỉ
    /// được để tiếng Việt ở các file trong <see cref="ExceptionMessageFiles"/>; vài chuỗi lẻ khác trong <see cref="Allowed"/>, mỗi
    /// chỗ một lý do. <c>Dev/</c>, <c>Editor/</c> (dữ liệu giả) không quét. Không dùng Unity: chạy cả bằng <c>dotnet test</c>.
    /// </summary>
    public class HardcodedTextTests
    {
        static readonly string[] ScanDirs = { "Assets/Games/Core", "Assets/Games/Runtime" };

        /// <summary>Chữ của server, không dịch: cả file.</summary>
        const string ServerTextFile = "Assets/Games/Core/Text/ServerTextSpec.cs";

        /// <summary>
        /// File được giữ lời ngoại lệ tiếng Việt (chuỗi nằm trong câu <c>throw</c> hay trong đối số <c>new …Exception(…)</c>).
        /// Chuỗi khác trong các file này vẫn bị quét.
        /// </summary>
        static readonly Dictionary<string, string> ExceptionMessageFiles = new Dictionary<string, string>
        {
            ["Assets/Games/Core/Text/TextTable.cs"] = "lỗi đọc chính bảng chữ JSON: không dùng được bảng chữ để báo lỗi của nó",
            ["Assets/Games/Core/Art/WeaponFx.cs"] = "lỗi định dạng file hiệu ứng vũ khí đi kèm game, chỉ ghi log",
            ["Assets/Games/Core/Art/FxSheet.cs"] = "lỗi định dạng file .fx đi kèm game, chỉ ghi log",
            ["Assets/Games/Core/Art/SpriteMeta.cs"] = "lỗi định dạng file .meta của ảnh đi kèm game, chỉ ghi log",
            ["Assets/Games/Core/Art/PetSheet.cs"] = "lỗi định dạng file thú cưng đi kèm game, chỉ ghi log",
            ["Assets/Games/Core/Map/MapData.cs"] = "lỗi định dạng file lưới bản đồ, chỉ ghi log",
            ["Assets/Games/Core/Items/ItemCatalog.cs"] = "dòng sai của bảng vật phẩm đi kèm game, chỉ ghi log",
            ["Assets/Games/Runtime/App/EncryptedBundleProvider.cs"] = "lỗi mở gói Addressables, Addressables ghi log",
            ["Assets/Games/Runtime/App/GameContent.cs"] = "lỗi nạp nền gửi báo crash và log, không hiện",
            ["Assets/Games/Core/Net/Packet.cs"] = "lỗi giải mã/ghi gói (lập trình hay server lệch giao thức); chỉ hiện sau câu đã dịch net.error.bad_packet",
            ["Assets/Games/Core/Net/Frame.cs"] = "lỗi khung gói (lập trình hay luồng lệch); chỉ hiện sau câu đã dịch net.error.bad_packet",
            ["Assets/Games/Core/Auth/AuthMessages.cs"] = "giá trị lạ trong gói đăng nhập; chỉ hiện sau câu đã dịch net.error.bad_packet",
            ["Assets/Games/Core/Daily/DailyMessages.cs"] = "loại lạ trong gói nhiệm vụ ngày; chỉ hiện sau câu đã dịch net.error.bad_packet",
            ["Assets/Games/Core/Clan/ClanMessages.cs"] = "loại lạ trong gói Sứ quân; chỉ hiện sau câu đã dịch net.error.bad_packet",
            ["Assets/Games/Core/Match3/Rules.cs"] ="bất biến của bàn cờ (lỗi lập trình)",
            ["Assets/Games/Core/Match3/Board.cs"] = "bất biến của bàn cờ (lỗi lập trình)",
            ["Assets/Games/Core/Match3/Refill.cs"] = "bất biến của bàn cờ (lỗi lập trình)",
        };

        /// <summary>Chuỗi lẻ được giữ: file, một đoạn của chuỗi, lý do.</summary>
        static readonly (string File, string Part, string Why)[] Allowed =
        {
            ("Assets/Games/Core/Map/PathPlanner.cs", "tìm đường: ", "PathSearchInfo.Failure, PathFollower.Failure: lý do cho test và đo, người chơi chỉ thấy QuestPathError"),
            ("Assets/Games/Core/AutoFarm/AutoSeekSearch.cs", "chỗ nghỉ", "AutoSeekSearch.Failure: lý do cho test và đo, người chơi không thấy"),
            ("Assets/Games/Runtime/App/ContentCache.cs", "không tạo được kho", "ContentCache.Error: ghi log, người chơi chỉ thấy mã lỗi (ContentSpec.ErrorCode)"),
            ("Assets/Games/Runtime/App/ContentCache.cs", "sai dung lượng", "ContentCache.Error: ghi log, người chơi chỉ thấy mã lỗi (ContentSpec.ErrorCode)"),
            ("Assets/Games/Runtime/App/ContentCache.cs", "chuyển LZ4 hỏng", "ContentCache.Error: ghi log, người chơi chỉ thấy mã lỗi (ContentSpec.ErrorCode)"),
            ("Assets/Games/Runtime/UI/Specs/BattleViewSpec.cs", "bàn lệch server", "DesyncLog: lời của ngoại lệ gửi báo crash (BattleController), không hiện"),
            ("Assets/Games/Runtime/UI/Screens/World/NpcDialog.cs", "NpcDialog (cũ)", "tên GameObject của hộp thoại cũ sắp huỷ, không hiện"),
        };

        // Chữ cái Latin có dấu (Latin-1, Latin Extended A/B, Latin Extended Additional của tiếng Việt) và dấu kết hợp; trừ × ÷.
        static readonly Regex Vietnamese = new Regex("[\u00C0-\u00D6\u00D8-\u00F6\u00F8-\u024F\u0300-\u0323\u1EA0-\u1EF9]");

        // Tên cuối của lời gọi log: Log, LogWarning, LogError, LogException, LogFormat… (không phải Login, Logout, Logo).
        static readonly Regex LogCall = new Regex(@"^Log(Warning|Error|Exception|Format|WarningFormat|ErrorFormat|Assertion)?$");

        static readonly HashSet<string> InspectorAttributes = new HashSet<string> { "Tooltip", "TooltipAttribute", "Header", "HeaderAttribute" };

        /// <summary>Một chuỗi trong code: vị trí (ký tự đầu, kể cả <c>$</c>/<c>@</c>), dòng, nội dung (lỗ <c>{…}</c> thay bằng <c>{}</c>).</summary>
        public sealed class Literal
        {
            public int Start, Line;
            public string Text = "";
            public bool InLog, InInspectorAttribute, InException;
        }

        static string Rel(string path) => path.Replace('\\', '/');

        static IEnumerable<string> SourceFiles() =>
            ScanDirs.Where(Directory.Exists).SelectMany(d => Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories)).Select(Rel);

        [Test]
        public void No_vietnamese_literals_outside_text_table()
        {
            var bad = new List<string>();
            foreach (string file in SourceFiles())
            {
                if (file == ServerTextFile) continue;
                foreach (Literal lit in Scan(File.ReadAllText(file)))
                {
                    if (!Vietnamese.IsMatch(lit.Text) || lit.InLog || lit.InInspectorAttribute) continue;
                    if (lit.InException && ExceptionMessageFiles.ContainsKey(file)) continue;
                    if (Allowed.Any(a => a.File == file && lit.Text.Contains(a.Part))) continue;
                    bad.Add($"{file}:{lit.Line}: \"{lit.Text}\"");
                }
            }
            Assert.IsEmpty(bad, "chữ tiếng Việt viết thẳng (đưa vào vi.json qua L.T/L.F, chữ server vào ServerTextSpec; xem games/README.md "
                                + "\"Thêm một chữ hiển thị\"):\n" + string.Join("\n", bad));
        }

        [Test]
        public void Allowlist_entries_are_still_needed()
        {
            var stale = new List<string>();
            foreach (KeyValuePair<string, string> e in ExceptionMessageFiles)
                if (!File.Exists(e.Key) || !Scan(File.ReadAllText(e.Key)).Any(l => l.InException && Vietnamese.IsMatch(l.Text)))
                    stale.Add(e.Key);
            foreach ((string file, string part, string _) in Allowed)
                if (!File.Exists(file) || !Scan(File.ReadAllText(file)).Any(l => l.Text.Contains(part)))
                    stale.Add($"{file}: {part}");
            Assert.IsEmpty(stale, "mục cho phép không còn dùng, xoá khỏi danh sách:\n" + string.Join("\n", stale));
        }

        [Test]
        public void Scanner_reads_every_kind_of_literal_and_skips_comments()
        {
            string src = string.Join("\n",
                "// \"Không\" trong comment",
                "/* \"Có\" */ char q = '\"'; char d = 'đ'; char e = '\\'';",
                "string a = \"Một \\\"hai\\\"\";",
                "string b = @\"Ba \"\"bốn\"\"\";",
                "string c = $\"Năm {(x ? \"Sáu\" : y)} {{bảy}}\";",
                "string f = $@\"Tám {z}\" + @$\"Chín\";",
                "#region \"không phải chuỗi\"",
                "string g = \"\\u1EA1\";");
            List<Literal> lits = Scan(src);
            CollectionAssert.AreEqual(new[] { "Một \"hai\"", "Ba \"bốn\"", "Năm {} {bảy}", "Sáu", "Tám {}", "Chín", "ạ" },
                lits.Select(l => l.Text).ToArray());
            CollectionAssert.AreEqual(new[] { 3, 4, 5, 5, 6, 6, 8 }, lits.Select(l => l.Line).ToArray());
        }

        [Test]
        public void Scanner_knows_log_inspector_and_exception_contexts()
        {
            string src = string.Join("\n",
                "[Tooltip(\"Một\")] public int a;",
                "[Header(\"Hai\")] public int b;",
                "void F() {",
                "    Debug.LogWarning($\"Ba {x}: \" +",
                "        $\"bốn {Name(\"năm\")}\");",
                "    CrashReports.Log(\"sáu\");",
                "    Logout(\"bảy\");",
                "    if (x) throw Error(\"tám\");",
                "    var e = new System.IO.InvalidDataException(\"chín\" + Foo(\"mười\"));",
                "    Show(() => { Debug.Log(\"a\"); }, \"mười một\");",
                "    Label(L.T(\"k\"), \"mười hai\");",
                "}");
            Dictionary<string, Literal> by = Scan(src).ToDictionary(l => l.Text);
            Assert.IsTrue(by["Một"].InInspectorAttribute);
            Assert.IsTrue(by["Hai"].InInspectorAttribute);
            Assert.IsTrue(by["Ba {}: "].InLog);
            Assert.IsTrue(by["bốn {}"].InLog);
            Assert.IsTrue(by["năm"].InLog, "chuỗi trong lỗ của chuỗi log");
            Assert.IsTrue(by["sáu"].InLog);
            Assert.IsFalse(by["bảy"].InLog, "Logout không phải log");
            Assert.IsTrue(by["tám"].InException);
            Assert.IsTrue(by["chín"].InException);
            Assert.IsTrue(by["mười"].InException);
            Assert.IsFalse(by["mười một"].InLog || by["mười một"].InException);
            Assert.IsFalse(by["mười hai"].InLog || by["mười hai"].InException || by["mười hai"].InInspectorAttribute);
        }

        /// <summary>
        /// Tách các chuỗi của một file C# 9: chuỗi thường, <c>@"…"</c>, <c>$"…"</c>, <c>$@"…"</c>/<c>@$"…"</c> (chuỗi trong lỗ
        /// <c>{…}</c> cũng tính), bỏ comment, ký tự đơn và dòng chỉ thị <c>#…</c>; rồi xét ngữ cảnh của từng chuỗi trên bản code đã
        /// che comment và chuỗi.
        /// </summary>
        public static List<Literal> Scan(string src)
        {
            var lits = new List<Literal>();
            var code = new StringBuilder(src);
            int i = 0;
            bool lineStart = true;
            while (i < src.Length)
            {
                char c = src[i];
                if (c == '\n') lineStart = true;
                else if (!char.IsWhiteSpace(c) && c != '#') lineStart = false;
                if (c == '#' && lineStart)
                {
                    int end = LineEnd(src, i);
                    Mask(code, i, end);
                    i = end;
                    continue;
                }
                if (c == '/' && At(src, i + 1) == '/')
                {
                    int end = LineEnd(src, i);
                    Mask(code, i, end);
                    i = end;
                    continue;
                }
                if (c == '/' && At(src, i + 1) == '*')
                {
                    int end = src.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    end = end < 0 ? src.Length : end + 2;
                    Mask(code, i, end);
                    i = end;
                    continue;
                }
                if (c == '\'')
                {
                    int end = CharEnd(src, i);
                    Mask(code, i, end);
                    i = end;
                    continue;
                }
                if (c == '"' || ((c == '$' || c == '@') && StringStartsAt(src, i)))
                {
                    int end = ReadString(src, i, lits);
                    Mask(code, i, end);
                    i = end;
                    continue;
                }
                i++;
            }
            string masked = code.ToString();
            var newlines = new List<int>();
            for (int k = 0; k < src.Length; k++)
                if (src[k] == '\n') newlines.Add(k);
            foreach (Literal lit in lits)
            {
                int n = newlines.BinarySearch(lit.Start);
                lit.Line = 1 + (n < 0 ? ~n : n);
                Classify(masked, lit);
            }
            return lits.OrderBy(l => l.Start).ToList();
        }

        static char At(string s, int i) => i < s.Length ? s[i] : '\0';

        static int LineEnd(string s, int i)
        {
            int end = s.IndexOf('\n', i);
            return end < 0 ? s.Length : end;
        }

        static void Mask(StringBuilder code, int from, int to)
        {
            for (int k = from; k < to && k < code.Length; k++)
                if (code[k] != '\n') code[k] = ' ';
        }

        static bool StringStartsAt(string s, int i)
        {
            int k = i;
            while (k < s.Length && (s[k] == '$' || s[k] == '@') && k - i < 2) k++;
            return k > i && At(s, k) == '"';
        }

        static int CharEnd(string s, int i)
        {
            int k = i + 1;
            if (At(s, k) == '\\') k += 2;
            else k++;
            while (k < s.Length && s[k] != '\'' && s[k] != '\n') k++;
            return Math.Min(s.Length, k + 1);
        }

        /// <summary>Đọc một chuỗi bắt đầu ở <paramref name="start"/> (tiền tố <c>$</c>/<c>@</c> nếu có); trả vị trí sau dấu đóng.</summary>
        static int ReadString(string s, int start, List<Literal> lits)
        {
            int i = start;
            bool verbatim = false, interpolated = false;
            while (s[i] == '$' || s[i] == '@')
            {
                if (s[i] == '@') verbatim = true;
                else interpolated = true;
                i++;
            }
            i++; // dấu "
            var lit = new Literal { Start = start };
            lits.Add(lit);
            var text = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i];
                if (interpolated && c == '{')
                {
                    if (At(s, i + 1) == '{')
                    {
                        text.Append('{');
                        i += 2;
                        continue;
                    }
                    i = ReadHole(s, i + 1, lits);
                    text.Append("{}");
                    continue;
                }
                if (interpolated && c == '}' && At(s, i + 1) == '}')
                {
                    text.Append('}');
                    i += 2;
                    continue;
                }
                if (verbatim)
                {
                    if (c == '"')
                    {
                        if (At(s, i + 1) == '"')
                        {
                            text.Append('"');
                            i += 2;
                            continue;
                        }
                        i++;
                        break;
                    }
                    text.Append(c);
                    i++;
                    continue;
                }
                if (c == '\\')
                {
                    i = Escape(s, i, text);
                    continue;
                }
                if (c == '"' || c == '\n')
                {
                    i++;
                    break;
                }
                text.Append(c);
                i++;
            }
            lit.Text = text.ToString();
            return i;
        }

        /// <summary>Đọc lỗ của chuỗi <c>$"…"</c> tới dấu <c>}</c> cân; chuỗi, ký tự trong lỗ cũng đọc. Trả vị trí sau dấu <c>}</c>.</summary>
        static int ReadHole(string s, int i, List<Literal> lits)
        {
            int depth = 1;
            while (i < s.Length)
            {
                char c = s[i];
                if (c == '"' || ((c == '$' || c == '@') && StringStartsAt(s, i)))
                {
                    i = ReadString(s, i, lits);
                    continue;
                }
                if (c == '\'')
                {
                    i = CharEnd(s, i);
                    continue;
                }
                if (c == '{') depth++;
                else if (c == '}' && --depth == 0) return i + 1;
                i++;
            }
            return i;
        }

        static int Escape(string s, int i, StringBuilder text)
        {
            char e = At(s, i + 1);
            int hex = e == 'u' ? 4 : e == 'U' ? 8 : 0;
            if (hex > 0 && i + 2 + hex <= s.Length)
            {
                int code = Convert.ToInt32(s.Substring(i + 2, hex), 16);
                text.Append(char.ConvertFromUtf32(code));
                return i + 2 + hex;
            }
            text.Append(e switch { 'n' => '\n', 't' => '\t', 'r' => '\r', '0' => '\0', _ => e });
            return i + 2;
        }

        /// <summary>
        /// Ngữ cảnh của chuỗi: đi lùi trên code đã che, qua các ngoặc đang mở bao quanh chuỗi tới đầu câu lệnh (<c>;</c>, hay <c>{</c>
        /// không cân); mỗi ngoặc tròn mở là một lời gọi, tên ngay trước nó quyết định log/attribute/ngoại lệ; có từ <c>throw</c> trong
        /// câu là lời ngoại lệ.
        /// </summary>
        static void Classify(string code, Literal lit)
        {
            int depth = 0;
            int k = lit.Start - 1;
            for (; k >= 0; k--)
            {
                char c = code[k];
                if (c == ')' || c == ']' || c == '}')
                {
                    depth++;
                    continue;
                }
                if (c == '(' || c == '[' || c == '{')
                {
                    if (depth > 0)
                    {
                        depth--;
                        continue;
                    }
                    if (c == '{') break;
                    if (c == '(')
                    {
                        string callee = CalleeBefore(code, k);
                        string last = callee.Substring(callee.LastIndexOf('.') + 1);
                        if (LogCall.IsMatch(last)) lit.InLog = true;
                        if (InspectorAttributes.Contains(last)) lit.InInspectorAttribute = true;
                        if (last.EndsWith("Exception", StringComparison.Ordinal)) lit.InException = true;
                    }
                    continue;
                }
                if (c == ';' && depth == 0) break;
            }
            string statement = code.Substring(k + 1, lit.Start - k - 1);
            if (Regex.IsMatch(statement, @"\bthrow\b")) lit.InException = true;
        }

        static string CalleeBefore(string code, int open)
        {
            int end = open;
            while (end > 0 && char.IsWhiteSpace(code[end - 1])) end--;
            int start = end;
            while (start > 0 && (char.IsLetterOrDigit(code[start - 1]) || code[start - 1] == '_' || code[start - 1] == '.')) start--;
            return code.Substring(start, end - start);
        }
    }
}
