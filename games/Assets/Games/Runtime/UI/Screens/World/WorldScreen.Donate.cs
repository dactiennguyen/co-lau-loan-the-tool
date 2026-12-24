using Games.Core.Donate;
using UnityEngine;

namespace Games.UI.Screens
{
    // Nút và cửa sổ Nạp Kim (docs/app/hud-windows.md#nút-nạp-kim).
    public sealed partial class WorldScreen
    {
        RemoteDonate _donate;
        bool _donateDirty, _donateArrived;
        DonateInfo _donateInfo;

        /// <summary>Công tắc của quản trị ứng với bản đang chạy; Editor tính là máy tính.</summary>
        public static DonatePlatforms DonatePlatform(RuntimePlatform p) => p switch
        {
            RuntimePlatform.Android => DonatePlatforms.Android,
            RuntimePlatform.IPhonePlayer => DonatePlatforms.Ios,
            _ => DonatePlatforms.Pc,
        };

        void AttachDonate(RemoteDonate donate)
        {
            if (_donate == donate) return;
            if (_donate != null)
            {
                _donate.Changed -= MarkDonate;
                _donate.InfoArrived -= DonateArrived;
            }
            _donate = donate;
            _donateArrived = false;
            _hud.DonateAsk = donate != null ? donate.Ask : (System.Func<bool>)null;
            if (_donate == null) return;
            _donate.Changed += MarkDonate;
            _donate.InfoArrived += DonateArrived;
            _donateDirty = true;
        }

        void MarkDonate() => _donateDirty = true;

        void DonateArrived(DonateInfo info)
        {
            _donateInfo = info;
            _donateArrived = true;
        }

        void ApplyDonate()
        {
            if (_donate == null) return;
            if (_donateDirty)
            {
                _donateDirty = false;
                _hud.State.DonateButton = (_donate.Shown & DonatePlatform(Application.platform)) != 0;
                if (_view != null) _hud.DonateUpdated();
            }
            if (!_donateArrived) return;
            _donateArrived = false;
            _hud.State.Donate = _donateInfo;
            _hud.DonateArrived();
        }
    }
}
