using System;
using Games.Core.AutoFarm;
using Games.Core.Text;
using Games.UI;
using UnityEngine;

namespace Games
{
    // docs/app/auto-power-saver.md#máy-tính-bấm-x-khi-đang-tự-động
    /// <summary>
    /// Bấm X (Alt+F4, Cmd+Q) trên máy tính khi tự động đang bật: chặn thoát (<see cref="Application.wantsToQuit"/>) và hỏi
    /// "Ẩn" (cửa sổ ẩn đi, tự động đánh tiếp) hay "Tắt hẳn". Luật ở <see cref="QuitGuard"/>.
    /// </summary>
    public sealed class QuitPrompt
    {
        readonly QuitGuard _guard = new QuitGuard();
        readonly AutoFarmController _auto;
        readonly Transform _parent;
        readonly bool _desktop;
        readonly Action _hide, _quit, _wake;
        GameObject _dialog;

        /// <param name="parent">nút trong canvas chính (hộp hỏi phủ cả canvas).</param>
        /// <param name="desktop">đang chạy bản máy tính (<see cref="DesktopWindow.IsPlayer"/>).</param>
        /// <param name="hide">ẩn cửa sổ (<see cref="DesktopWindow.Hide"/>).</param>
        /// <param name="quit">thoát thật (<see cref="Application.Quit()"/>).</param>
        /// <param name="wake">đưa game lên lại và tắt màn treo máy để thấy hộp hỏi (<see cref="DesktopWindow.Show"/>,
        /// <see cref="PowerSaverOverlay.Unlock"/>).</param>
        public QuitPrompt(AutoFarmController auto, Transform parent, bool desktop, Action hide, Action quit, Action wake)
        {
            _auto = auto;
            _parent = parent;
            _desktop = desktop;
            _hide = hide;
            _quit = quit;
            _wake = wake;
        }

        /// <summary>Hộp hỏi đang hiện.</summary>
        public GameObject Dialog => _dialog;

        /// <summary>Gắn vào <see cref="Application.wantsToQuit"/>: true là cho thoát.</summary>
        public bool OnWantsToQuit()
        {
            // Hộp hỏi bị gỡ mà không chọn (vd. đổi màn xoá lớp phủ): hỏi lại.
            if (_guard.Asking && _dialog == null) _guard.Closed();
            switch (_guard.OnQuitRequest(_desktop, _auto != null && _auto.Active))
            {
                case QuitDecision.Quit:
                    return true;
                case QuitDecision.Ask:
                    _wake?.Invoke();
                    _dialog = UiKit.Ask(_parent, L.T("app.quit.body"), ChooseHide, ChooseQuit, L.T("app.quit.hide"), L.T("app.quit.exit"));
                    return false;
                default:
                    return false;
            }
        }

        /// <summary>Thoát không hỏi: chọn Tắt hẳn, hay game tự thoát (đổi màn dọc/ngang, bản cập nhật bắt buộc).</summary>
        public void QuitNow()
        {
            _guard.Allow();
            _quit?.Invoke();
        }

        /// <summary>Nút Ẩn: đóng hộp, ẩn cửa sổ; tự động chạy tiếp.</summary>
        public void ChooseHide()
        {
            _guard.Closed();
            _dialog = null;
            _hide?.Invoke();
        }

        /// <summary>Nút Tắt hẳn.</summary>
        public void ChooseQuit()
        {
            _dialog = null;
            QuitNow();
        }
    }
}
