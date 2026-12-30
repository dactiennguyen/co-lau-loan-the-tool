using Games.Core.Smith;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        /// <summary>Pháp sư của server (Online); null: nguồn giả <see cref="OfflineMocks.Smith"/> trên túi của HUD.</summary>
        public ISmithService Smith;

        /// <summary>Mở cửa sổ Pháp sư của một nút menu NPC 161; <paramref name="bothUpgrades"/>: Nâng cấp có công tắc Thường / Cẩn thận.</summary>
        public void OpenSmith(SmithMode mode, bool bothUpgrades = false)
        {
            ISmithService service = Smith ?? Mocks?.Smith?.Invoke(State);
            if (service == null)
            {
                UiKit.Toast(_root, NotConnected);
                return;
            }
            _windows.Smith(mode, service, bothUpgrades);
        }

        /// <summary>Cửa sổ Pháp sư đang mở (mock, test); null khi không mở.</summary>
        internal SmithBench SmithBench => _windows.SmithBench;
    }
}
