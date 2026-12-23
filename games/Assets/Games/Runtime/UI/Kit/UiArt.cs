using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI
{
    /// <summary>Bộ ảnh mà bộ dựng vẽ theo khoá (<c>HudArt</c>, <c>BattleArt</c> ở Screens cài đặt).</summary>
    public interface IUiArt
    {
        Sprite Get(string key);

        /// <summary>Số điểm ảnh của tệp ảnh trên một đơn vị sân khấu.</summary>
        float Density(string key);

        /// <summary>Cỡ tự nhiên (đơn vị sân khấu); khoá không có thì 0.</summary>
        Vector2 Size(string key);

        /// <summary>Ảnh chín ô, mép tính theo đơn vị sân khấu; khoá không có thì null.</summary>
        Sprite Sliced(string key, float left, float right, float top, float bottom);
    }

    /// <summary>Phông chữ của HUD (<c>HudArt</c>).</summary>
    public interface IUiFonts
    {
        /// <summary>chelthm: chữ đậm.</summary>
        Font Heading { get; }

        /// <summary>chelthm_regular: chữ thường.</summary>
        Font Body { get; }

        /// <summary>azuki: chữ tiêu đề.</summary>
        Font Title { get; }
    }

    /// <summary>Tấm hoạt cảnh <c>.fx</c> theo số tấm (<c>BattleArt</c>).</summary>
    public interface IFxArt
    {
        FxSheet Fx(int id);
        Texture2D Picture(int id);
    }

    /// <summary>
    /// Bộ ảnh của bộ dựng. Kit không biết kiểu <c>HudArt</c>/<c>BattleArt</c> (ở Screens, giữ nguyên tên và namespace vì là
    /// ScriptableObject trong gói dữ liệu): nạp theo địa chỉ và chỉ dùng qua <see cref="IUiArt"/>, <see cref="IUiFonts"/>,
    /// <see cref="IFxArt"/>. Cùng địa chỉ, cùng bộ nhớ tạm của <see cref="GameContent"/> nên là cùng một đối tượng với
    /// <c>HudArt.Load()</c>/<c>BattleArt.Load()</c>.
    /// </summary>
    public static class UiArt
    {
        static ScriptableObject _hud, _boot, _battle;

        /// <summary>Bộ ảnh HUD; chưa tải xong dữ liệu (màn tải) thì là bộ ảnh khởi động trong bản cài (<see cref="ContentSpec.BootArt"/>).</summary>
        public static IUiArt Hud
        {
            get
            {
                if (_hud == null) _hud = GameContent.Load<ScriptableObject>(HudArtSpec.Resource);
                if (_hud != null) return _hud as IUiArt;
                if (_boot == null) _boot = Resources.Load<ScriptableObject>(ContentSpec.BootArt);
                return _boot != null ? _boot as IUiArt : null;
            }
        }

        /// <summary>Bộ ảnh trận (cả tấm hoạt cảnh: <see cref="IFxArt"/>).</summary>
        public static IUiArt Battle
        {
            get
            {
                if (_battle == null) _battle = GameContent.Load<ScriptableObject>(BattleViewSpec.ArtResource);
                return _battle != null ? _battle as IUiArt : null;
            }
        }

        public static IUiFonts Fonts => Hud as IUiFonts;
        public static Font Heading => Fonts?.Heading;
        public static Font Body => Fonts?.Body;
        public static Font Title => Fonts?.Title;
    }
}
