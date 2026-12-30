using System;
using System.Collections.Generic;
using System.Text;

namespace Games.Core.Text
{
    /// <summary>
    /// Bảng chữ của một ngôn ngữ: JSON lồng nhau (<c>{"smith": {"window": {"upgrade_word": "Nâng cấp"}}}</c>) đọc thành bảng phẳng
    /// <c>"smith.window.upgrade_word" → "Nâng cấp"</c>. Lá chỉ là chuỗi; số, mảng, true/false/null, khoá trùng (cả khi trùng sau khi làm
    /// phẳng) đều là lỗi <see cref="FormatException"/>. Nhận chuỗi JSON (Core không dùng Unity): bản game đọc
    /// <c>Resources/i18n/vi.json</c> ở <c>Runtime/App/TextLoader</c>.
    /// </summary>
    public sealed class TextTable
    {
        readonly Dictionary<string, string> _texts;

        TextTable(Dictionary<string, string> texts) => _texts = texts;

        /// <summary>Bảng rỗng: mọi khoá đều thiếu.</summary>
        public static TextTable Empty { get; } = new TextTable(new Dictionary<string, string>());

        /// <summary>Số khoá.</summary>
        public int Count => _texts.Count;

        /// <summary>Mọi khoá phẳng (thứ tự không định).</summary>
        public IEnumerable<string> Keys => _texts.Keys;

        /// <summary>Chữ của <paramref name="key"/>; false khi bảng không có khoá đó.</summary>
        public bool TryGet(string key, out string text)
        {
            if (_texts.TryGetValue(key, out string? found))
            {
                text = found;
                return true;
            }
            text = "";
            return false;
        }

        /// <summary>Đọc JSON; lỗi cú pháp, lá không phải chuỗi hay khoá trùng ném <see cref="FormatException"/> (kèm vị trí, khoá).</summary>
        public static TextTable Parse(string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            var reader = new Reader(json);
            var texts = new Dictionary<string, string>(StringComparer.Ordinal);
            reader.Skip();
            reader.Object("", texts);
            reader.Skip();
            if (!reader.AtEnd) throw reader.Error("thừa chữ sau '}' cuối");
            return new TextTable(texts);
        }

        sealed class Reader
        {
            readonly string _s;
            int _i;

            public Reader(string s)
            {
                _s = s;
                // TextAsset hay File.ReadAllText có thể giữ BOM đầu file.
                if (_s.Length > 0 && _s[0] == '﻿') _i = 1;
            }

            public bool AtEnd => _i >= _s.Length;

            public FormatException Error(string what) => new FormatException($"Bảng chữ JSON: {what} (vị trí {_i})");

            public void Skip()
            {
                while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++;
            }

            char Next()
            {
                if (_i >= _s.Length) throw Error("hết giữa chừng");
                return _s[_i];
            }

            public void Object(string prefix, Dictionary<string, string> texts)
            {
                if (Next() != '{') throw Error("cần '{'");
                _i++;
                Skip();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                if (Next() == '}')
                {
                    _i++;
                    return;
                }
                while (true)
                {
                    Skip();
                    string name = String();
                    if (name.Length == 0) throw Error("khoá rỗng");
                    if (!seen.Add(name)) throw Error($"khoá trùng \"{prefix}{name}\"");
                    string key = prefix + name;
                    Skip();
                    if (Next() != ':') throw Error("cần ':'");
                    _i++;
                    Skip();
                    char c = Next();
                    if (c == '{') Object(key + ".", texts);
                    else if (c == '"')
                    {
                        if (texts.ContainsKey(key)) throw Error($"khoá trùng \"{key}\"");
                        texts[key] = String();
                    }
                    else throw Error($"khoá \"{key}\": chỉ nhận chuỗi hay object");
                    Skip();
                    c = Next();
                    _i++;
                    if (c == ',') continue;
                    if (c == '}') return;
                    _i--;
                    throw Error("cần ',' hay '}'");
                }
            }

            string String()
            {
                if (Next() != '"') throw Error("cần chuỗi");
                _i++;
                var sb = new StringBuilder();
                while (true)
                {
                    char c = Next();
                    _i++;
                    if (c == '"') return sb.ToString();
                    if (c != '\\')
                    {
                        sb.Append(c);
                        continue;
                    }
                    char e = Next();
                    _i++;
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (_i + 4 > _s.Length) throw Error("\\u thiếu số");
                            sb.Append((char)Convert.ToInt32(_s.Substring(_i, 4), 16));
                            _i += 4;
                            break;
                        default: throw Error($"thoát lạ '\\{e}'");
                    }
                }
            }
        }
    }
}
