using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Games.EditorTools;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Mọi ảnh trong <c>Assets/GameAssets</c> (trừ font) phải nén GPU cho cả ba nền tảng, như <c>LicensedTextureImporter</c>
    /// đặt: Android và iOS ASTC 4×4, máy tính BC7. Thiếu thì ảnh để RGBA32, tốn RAM gấp 4: iOS tới build 7 thiếu khối
    /// iPhone, hơn 1,5 GB RAM lúc vào bản đồ, iPhone 4 GB bị iOS đóng app (06/12). Riêng các tấm trong
    /// <c>TextureFilterSpec.UncompressedFiles</c> (đồ 151, ASTC làm nhoè) phải RGBA32 cả ba nền tảng. Đọc file .meta, không cần Unity.
    /// </summary>
    public class TextureCompressionTests
    {
        const string Root = "Assets/GameAssets";
        const string FontDir = "Assets/GameAssets/fonts/";

        const int Astc4x4 = 48, Bc7 = 25, Rgba32 = 4;

        static readonly (string target, int format)[] Required =
        {
            ("Android", Astc4x4),
            ("iPhone", Astc4x4),
            ("Standalone", Bc7),
        };

        static IEnumerable<string> ImageMetas() =>
            Directory.GetFiles(Root, "*.meta", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/'))
                .Where(p => p.EndsWith(".png.meta") || p.EndsWith(".jpg.meta"))
                .Where(p => !p.StartsWith(FontDir));

        /// <summary>Khối platformSettings của một nền tảng: (overridden, textureFormat), không có thì null.</summary>
        static (int overridden, int format)? Platform(string meta, string target)
        {
            Match m = Regex.Match(meta, @"buildTarget: " + target + @"\n((?:    .*\n)+)");
            if (!m.Success) return null;
            string block = m.Groups[1].Value;
            int Field(string name) => int.Parse(Regex.Match(block, name + @": (-?\d+)").Groups[1].Value);
            return (Field("overridden"), Field("textureFormat"));
        }

        [Test]
        public void Every_game_image_is_gpu_compressed_on_every_platform()
        {
            if (!Directory.Exists(Root)) Assert.Ignore("Không thấy " + Root);
            var metas = ImageMetas().ToList();
            Assert.Greater(metas.Count, 1000, "Đọc thiếu ảnh trong " + Root);
            var wrong = new List<string>();
            foreach (string path in metas)
            {
                string meta = File.ReadAllText(path).Replace("\r\n", "\n");
                bool raw = TextureFilterSpec.Uncompressed(path.Substring(0, path.Length - ".meta".Length));
                foreach (var (target, compressed) in Required)
                {
                    int format = raw ? Rgba32 : compressed;
                    if (Platform(meta, target) != (1, format))
                        wrong.Add($"{path}: {target} {Platform(meta, target)?.ToString() ?? "thiếu"}");
                }
            }
            Assert.IsEmpty(wrong,
                "Ảnh chưa nén đủ nền tảng (mở lại ảnh trong Unity để LicensedTextureImporter ghi lại .meta):\n"
                + string.Join("\n", wrong.Take(20)));
        }
    }
}
