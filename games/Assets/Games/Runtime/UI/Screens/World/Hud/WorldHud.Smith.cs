using Games.Core.Net;
using Games.Core.World;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        /// <summary>Pháp sư của server (Online); null: nguồn giả <see cref="SmithSource.Offline"/> trên túi của HUD.</summary>
        public ISmithService Smith;

        /// <summary>Mở cửa sổ Pháp sư của một nút menu NPC 161.</summary>
        public void OpenSmith(SmithMode mode)
        {
            ISmithService service = Smith ?? SmithSource.Offline?.Invoke(State);
            if (service == null)
            {
                UiKit.Toast(_root, NotConnected);
                return;
            }
            _windows.Smith(mode, service);
        }

        /// <summary>Cửa sổ Pháp sư đang mở (mock, test); null khi không mở.</summary>
        internal SmithBench SmithBench => _windows.SmithBench;
    }
}
