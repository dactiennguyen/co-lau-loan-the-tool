using System;
using System.IO;
using NUnit.Framework;

/// <summary>
/// Chỉ có trong `dotnet test` (không nằm trong Assets): đặt thư mục làm việc về gốc project Unity (`games/`)
/// như khi chạy trong Unity, để các test đọc file theo đường dẫn tương đối (`Assets/Games/Resources/…`).
/// </summary>
[SetUpFixture]
public sealed class DotnetSetup
{
    [OneTimeSetUp]
    public void UseUnityProjectRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Assets", "Games")))
            {
                Directory.SetCurrentDirectory(dir.FullName);
                return;
            }
        }
        throw new DirectoryNotFoundException("Không tìm thấy gốc project Unity (thư mục có Assets/Games).");
    }
}
