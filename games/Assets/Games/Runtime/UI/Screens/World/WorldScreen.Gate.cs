using System;
using System.Collections.Generic;
using Games.Core.Map;

namespace Games.UI.Screens
{
    // docs/app/events/06-map-mobs.md#chờ-qua-cổng
    public sealed partial class WorldScreen
    {
        GateWait _gateWait;

        GateWait Gate => _gateWait ??= new GateWait
        {
            OnGate = () => _view?.GateNear != null,
            Restored = () =>
            {
                _view?.Body?.DropKeyFlags();
                _view?.Body?.Stand();
            },
        };

        void EnterServerGate(MapPlace gate)
        {
            if (_view == null || gate == null) return;
            RemoteWorld remote = _remote;
            Func<bool> send = () =>
            {
                if (_view.Body != null)
                    remote.FlushMove(_view.Feet.x, _view.Feet.y, (int)_view.Body.State, _view.Body.FacingRight, (long)(GameClock.UnscaledTimeAsDouble * 1000));
                return remote.UsePortal(gate.id);
            };
            if (_gatePressed) Gate.Press(Root, send);
            else Gate.Enter(Root, send);
        }

        // Cổng đang được vào bằng nút "Vào" (lệnh 101 không xét q), không phải bằng phím.
        bool _gatePressed;

        // docs/app/map-travel.md: Vào thành trên Bản đồ thế giới chờ như qua cổng (hộp "Vui lòng chờ...", tắt khi có Map hay
        // Notice). Không có cổng để đứng nên không giữ cờ đã gửi.
        GateWait _regionWait;

        GateWait RegionWait => _regionWait ??= new GateWait { OnGate = () => false };

        void OnRegionRequested() => RegionWait.Enter(Root, () => true);

        void RequestWorldMap() => _remote?.RequestWorldMap();

        // Gói WorldMap: đổ cấp, khoá vào HUD. Sau biển "Bản đồ" (Open) thì tắt hộp chờ của cổng như s2c/13 ("M99", …) của game gốc,
        // nhân vật vẫn đứng ở biển (đi khỏi biển rồi quay lại mới gửi lại), rồi mở Bản đồ thế giới.
        void OnWorldMap(WorldMapInfo info)
        {
            ApplyWorldMap(_hud.State, info, _view != null ? _view.Map.id : -1);
            if (info.Open)
            {
                _gateWait?.Noticed();
                if (_view != null) _hud.ShowWorldMap();
            }
            else _hud.WorldMapUpdated();
        }

        /// <summary>
        /// Cấp, khoá từng dòng của gói WorldMap vào <see cref="HudState.WorldRegions"/>; null (server chưa gửi) thì bỏ dữ liệu mẫu,
        /// mọi dòng mở, cấp 0 cho tới khi gói tới. Vùng đang đứng theo mã bản đồ đang hiện (dòng = mã − 1, như
        /// <c>sqbx.a(sqjn[], String)</c> tìm mapId trong 17 mục đầu); chưa có bản đồ thì của gói.
        /// </summary>
        internal static void ApplyWorldMap(HudState s, WorldMapInfo info, int mapId)
        {
            s.WorldRegions = new List<HudState.WorldRegion>();
            if (info != null)
                foreach (WorldMapRow r in info.Rows) s.WorldRegions.Add(new HudState.WorldRegion { Level = r.Level, Locked = r.Locked });
            int current = mapId > 0 ? mapId - 1 : info != null ? info.Current : -1;
            s.CurrentRegion = WorldMapRules.InRange(current) ? current : -1;
        }

        void TrackGate()
        {
            if (_view != null && _view.GateNear == null) _gateWait?.Left();
            ShowGateCommand();
        }

        GateCommand _gateCommand;

        void ShowGateCommand()
        {
            _gateCommand ??= new GateCommand(_hud.ActionButton);
            _gateCommand.Update(_view?.GateNear != null, _gateWait != null && _gateWait.Waiting, _result != null, PressGate);
        }

        void PressGate()
        {
            if (_view == null || _gateWait != null && _gateWait.Waiting) return;
            // sqir.d nhánh 101: sqcf.b() (xoá cờ phím), sqlp.f(0) (đứng) trước khi gửi, như z().
            _view.Body?.DropKeyFlags();
            _view.Body?.Stand();
            _gatePressed = true;
            try { _view.EnterGate(); }
            finally { _gatePressed = false; }
            ShowGateCommand();
        }
    }

    /// <summary>
    /// Nút "Vào" của HUD (docs/app/map-travel.md#hộp-chờ-và-nút-vào): hiện khi đứng ở cổng (<c>sqir.N</c>, biển hay vòng xoáy),
    /// ẩn khi hộp "Vui lòng chờ..." đang mở (<c>sqir.g()</c> chỉ ra lệnh 101 khi <c>aa</c> = 0) và trả lại khi bị từ chối hay hết
    /// giờ (<c>sqir.z()</c>). Hộp kết quả trận giữ nút cho "Đóng" thì nhường, không xoá nút của hộp.
    /// </summary>
    sealed class GateCommand
    {
        readonly HudActionButton _button;

        public GateCommand(HudActionButton button) { _button = button; }

        public bool Shown { get; private set; }

        public void Update(bool atGate, bool waiting, bool taken, System.Action press)
        {
            bool want = atGate && !waiting && !taken;
            if (want == Shown) return;
            Shown = want;
            if (want) _button.Set(MapEntitySpec.Portal.EnterLabel, press);
            else if (!taken) _button.Clear();
        }
    }
}
