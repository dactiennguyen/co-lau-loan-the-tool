using System;
using System.Collections.Generic;
using Games.Core.Map;

namespace Games.UI.Screens
{
    // docs/app/events/06-map-mobs.md#chờ-qua-cổng
    /// <summary>Qua cổng (hộp chờ, nút "Vào") và Vào thành trên Bản đồ thế giới.</summary>
    sealed class WorldGate
    {
        GateWait _gateWait;

        public WorldGate(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        GateWait Gate => _gateWait ??= new GateWait
        {
            OnGate = () => Host._view?.GateNear != null,
            Restored = () =>
            {
                Host._view?.Body?.DropKeyFlags();
                Host._view?.Body?.Stand();
                // sqir.z() → sqa.i(): tìm đường đang bấm "Vào" thì dừng im (docs/app/quest-pathfind.md#qua-cổng-sang-bản-đồ-khác).
                Host.PathDriver.GateRefused();
            },
        };

        internal void EnterServerGate(MapPlace gate)
        {
            if (Host._view == null || gate == null) return;
            RemoteWorld remote = Host._remote;
            Func<bool> send = () =>
            {
                MapView view = Host._view;
                if (view.Body != null)
                    remote.FlushMove(view.Feet.x, view.Feet.y, (int)view.Body.State, view.Body.FacingRight, (long)(GameClock.UnscaledTimeAsDouble * 1000));
                return remote.UsePortal(gate.id);
            };
            if (_gatePressed) Gate.Press(Host.Root, send);
            else Gate.Enter(Host.Root, send);
        }

        // Cổng đang được vào bằng nút "Vào" (lệnh 101 không xét q), không phải bằng phím.
        bool _gatePressed;

        // docs/app/map-travel.md: Vào thành trên Bản đồ thế giới chờ như qua cổng (hộp "Vui lòng chờ...", tắt khi có Map hay
        // Notice). Không có cổng để đứng nên không giữ cờ đã gửi.
        GateWait _regionWait;

        GateWait RegionWait => _regionWait ??= new GateWait { OnGate = () => false };

        internal void OnRegionRequested() => RegionWait.Enter(Host.Root, () => true);

        internal void RequestWorldMap() => Host._remote?.RequestWorldMap();

        // Gói WorldMap: đổ cấp, khoá vào HUD. Sau biển "Bản đồ" (Open) thì tắt hộp chờ của cổng như s2c/13 ("M99", …) của game gốc,
        // nhân vật vẫn đứng ở biển (đi khỏi biển rồi quay lại mới gửi lại), rồi mở Bản đồ thế giới.
        internal void OnWorldMap(WorldMapInfo info)
        {
            ApplyWorldMap(Host._hud.State, info, Host._view != null ? Host._view.Map.id : -1);
            if (info.Open)
            {
                _gateWait?.Noticed();
                if (Host._view != null) Host._hud.ShowWorldMap();
            }
            else Host._hud.WorldMapUpdated();
        }

        /// <summary>
        /// Cấp, khoá từng dòng của gói WorldMap vào <see cref="WorldMapState.Regions"/> (vùng thiếu dòng: khoá); null (server chưa gửi) thì bỏ dữ liệu mẫu,
        /// mọi dòng mở, cấp 0 cho tới khi gói tới. Vùng đang đứng theo mã bản đồ đang hiện (dòng = mã − 1, như
        /// <c>sqbx.a(sqjn[], String)</c> tìm mapId trong 17 mục đầu; vùng = ô có dòng đó, <see cref="WorldMapRules.RegionOfRow"/>);
        /// chưa có bản đồ thì của gói.
        /// </summary>
        internal static void ApplyWorldMap(HudState s, WorldMapInfo info, int mapId)
        {
            s.WorldMap.Regions = new List<WorldMapState.WorldRegion>();
            if (info != null)
                foreach (WorldMapRow r in info.Rows) s.WorldMap.Regions.Add(new WorldMapState.WorldRegion { Level = r.Level, Locked = r.Locked });
            int row = mapId > 0 ? mapId - 1 : info != null ? info.Current : -1;
            s.WorldMap.CurrentRegion = WorldMapRules.RegionOfRow(row);
        }

        internal void TrackGate()
        {
            if (Host._view != null && Host._view.GateNear == null) _gateWait?.Left();
            ShowGateCommand();
        }

        /// <summary>Bỏ hộp chờ của cổng và của Vào thành (màn ẩn, bỏ bản đồ).</summary>
        internal void Drop()
        {
            _gateWait?.Drop();
            _regionWait?.Drop();
        }

        /// <summary>Hộp "Vui lòng chờ..." của cổng đang mở (<c>sqir.e()</c> = <c>aa</c>).</summary>
        internal bool Waiting => _gateWait != null && _gateWait.Waiting;

        /// <summary>Gói Map tới: hết chờ.</summary>
        internal void Arrived()
        {
            _gateWait?.Arrived();
            _regionWait?.Arrived();
        }

        /// <summary>Notice tới (server từ chối): hết chờ.</summary>
        internal void Noticed()
        {
            _gateWait?.Noticed();
            _regionWait?.Noticed();
        }

        GateCommand _gateCommand;

        void ShowGateCommand()
        {
            _gateCommand ??= new GateCommand(Host._hud.ActionButton);
            _gateCommand.Update(Host._view?.GateNear != null, _gateWait != null && _gateWait.Waiting, Host.Result != null, PressGate);
        }

        internal void PressGate()
        {
            if (Host._view == null || _gateWait != null && _gateWait.Waiting) return;
            // sqir.d nhánh 101: sqcf.b() (xoá cờ phím), sqlp.f(0) (đứng) trước khi gửi, như z().
            Host._view.Body?.DropKeyFlags();
            Host._view.Body?.Stand();
            _gatePressed = true;
            try { Host._view.EnterGate(); }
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
