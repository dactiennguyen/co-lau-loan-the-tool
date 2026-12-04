using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Games.Core.Text;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Bảng chữ (<see cref="TextTable"/>, <see cref="L"/>) và các file <c>Resources/i18n/*.json</c>: JSON hợp lệ, không trùng khoá,
    /// mọi khoá code gọi có trong <c>vi.json</c>, không có khoá thừa, placeholder của mọi ngôn ngữ khớp <c>vi</c>
    /// (docs/remake/unity-refactor.md mục F). Không dùng Unity: chạy cả bằng <c>dotnet test</c> (thư mục làm việc là <c>games/</c>).
    /// </summary>
    public class TextTableTests
    {
        const string I18nDir = "Assets/Games/Resources/i18n";
        static readonly string[] CodeDirs = { "Assets/Games/Core", "Assets/Games/Runtime", "Assets/Games/Dev" };
        static readonly Regex KeyShape = new Regex(@"^[a-z][a-z0-9_]*(\.[a-z0-9_]+)+$");
        static readonly Regex Literal = new Regex("\"((?:[^\"\\\\\\n]|\\\\.)*)\"");

        // Chỗ code nhận khoá: L.T("k"), L.F("k", …), constructor nhận khoá (Region của HudWorldMapSpec), và mọi chuỗi trong
        // new TextList(…) / new TextMap { … }.
        static readonly Regex KeyCall = new Regex("(?:\\bL\\.[TF]|\\bnew Region)\\(\\s*\"([^\"]+)\"");
        static readonly Regex KeyBlock = new Regex(@"new TextList\((?<b>[^)]*)\)|new TextMap\s*\{(?<b>[^;]*?)\};");

        static string ViPath => Path.Combine(I18nDir, "vi.json");

        static TextTable Vi => TextTable.Parse(File.ReadAllText(ViPath));

        static IEnumerable<string> CodeFiles() =>
            CodeDirs.Where(Directory.Exists).SelectMany(d => Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories));

        static IEnumerable<string> Languages() => Directory.EnumerateFiles(I18nDir, "*.json");

        [Test]
        public void Nested_objects_become_dotted_keys()
        {
            TextTable t = TextTable.Parse("﻿{ \"smith\": { \"tab\": { \"upgrade\": \"Nâng cấp\" } }, \"common\": { \"q\": \"a\\\"b\\n\\u0041\" } }");
            Assert.AreEqual(2, t.Count);
            Assert.IsTrue(t.TryGet("smith.tab.upgrade", out string text));
            Assert.AreEqual("Nâng cấp", text);
            Assert.IsTrue(t.TryGet("common.q", out text));
            Assert.AreEqual("a\"b\nA", text);
            Assert.IsFalse(t.TryGet("smith.tab", out _));
        }

        [TestCase("{ \"a\": \"x\", \"a\": \"y\" }")]
        [TestCase("{ \"a\": { \"b\": \"x\" }, \"a\": { \"c\": \"y\" } }")]
        [TestCase("{ \"a\": 1 }")]
        [TestCase("{ \"a\": [\"x\"] }")]
        [TestCase("{ \"a\": \"x\" ")]
        [TestCase("{ \"a\": \"x\" } }")]
        [TestCase("{ \"a\" \"x\" }")]
        public void Bad_json_duplicate_keys_and_non_text_leaves_are_errors(string json)
        {
            Assert.Throws<FormatException>(() => TextTable.Parse(json));
        }

        [Test]
        public void Named_placeholders_format_like_interpolation()
        {
            Assert.AreEqual("Tối đa 9 viên đá", L.Format("Tối đa {max} viên đá", ("max", 9)));
            Assert.AreEqual("Cần 20 Băng Tâm (đang có 2)", L.Format("Cần {need} {name} (đang có {have})", ("need", 20), ("name", "Băng Tâm"), ("have", 2L)));
            Assert.AreEqual($"{1234567:N0}|{0.5f}", L.Format("{n:N0}|{f}", ("n", 1234567), ("f", 0.5f)));
            Assert.AreEqual("{x} {y} a", L.Format("{{x}} {y} {z}", ("z", "a")), "{{ }} là ngoặc, tên lạ giữ nguyên");
            Assert.AreEqual("[]", L.Format("[{v}]", ("v", null)));
            CollectionAssert.AreEqual(new[] { "have", "name", "need" }, L.Placeholders("Cần {need} {name:N0} (đang có {have}) {{x}}"));
        }

        [Test]
        public void Missing_key_shows_the_key()
        {
            Assert.AreEqual("no.such.key", L.T("no.such.key"));
            Assert.AreEqual("no.such.key", L.F("no.such.key", ("x", 1)));
        }

        [Test]
        public void Vi_table_is_the_one_in_use()
        {
            TextTable vi = Vi;
            foreach (string key in vi.Keys)
            {
                vi.TryGet(key, out string text);
                Assert.AreEqual(text, L.T(key), key);
            }
        }

        [Test]
        public void Every_language_file_is_valid_json_with_well_formed_keys()
        {
            Assert.IsTrue(File.Exists(ViPath), ViPath);
            foreach (string file in Languages())
            {
                TextTable t = TextTable.Parse(File.ReadAllText(file));
                Assert.Greater(t.Count, 0, file);
                foreach (string key in t.Keys) Assert.IsTrue(KeyShape.IsMatch(key), $"{file}: khoá \"{key}\" phải là chữ thường, nối bằng dấu chấm");
            }
        }

        [Test]
        public void Every_key_used_in_code_is_in_vi()
        {
            TextTable vi = Vi;
            var missing = new List<string>();
            foreach (string file in CodeFiles())
            {
                string src = File.ReadAllText(file);
                var keys = new List<string>();
                foreach (Match m in KeyCall.Matches(src)) keys.Add(m.Groups[1].Value);
                foreach (Match m in KeyBlock.Matches(src))
                    foreach (Match lit in Literal.Matches(m.Groups["b"].Value)) keys.Add(lit.Groups[1].Value);
                foreach (string key in keys)
                    if (!vi.TryGet(key, out _)) missing.Add($"{file}: {key}");
            }
            Assert.IsEmpty(missing, "khoá không có trong vi.json:\n" + string.Join("\n", missing));
        }

        [Test]
        public void Every_vi_key_is_used_in_code()
        {
            var literals = new HashSet<string>(StringComparer.Ordinal);
            foreach (string file in CodeFiles())
                foreach (Match m in Literal.Matches(File.ReadAllText(file))) literals.Add(m.Groups[1].Value);
            string[] unused = Vi.Keys.Where(k => !literals.Contains(k)).OrderBy(k => k, StringComparer.Ordinal).ToArray();
            Assert.IsEmpty(unused, "khoá thừa trong vi.json:\n" + string.Join("\n", unused));
        }

        [Test]
        public void Every_language_has_the_placeholders_of_vi()
        {
            TextTable vi = Vi;
            var wrong = new List<string>();
            foreach (string file in Languages())
            {
                TextTable t = TextTable.Parse(File.ReadAllText(file));
                foreach (string key in t.Keys)
                {
                    t.TryGet(key, out string text);
                    if (!vi.TryGet(key, out string viText))
                    {
                        wrong.Add($"{file}: {key} không có trong vi.json");
                        continue;
                    }
                    if (!L.Placeholders(text).SequenceEqual(L.Placeholders(viText)))
                        wrong.Add($"{file}: {key} có {{{string.Join(",", L.Placeholders(text))}}}, vi có {{{string.Join(",", L.Placeholders(viText))}}}");
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }
    }
}
