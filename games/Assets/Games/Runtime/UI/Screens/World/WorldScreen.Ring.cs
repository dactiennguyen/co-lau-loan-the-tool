using Games.Core.AutoFarm;
using FarmLoop = Games.Core.AutoFarm.AutoFarmSpec.Loop;
using FarmText = Games.Core.AutoFarm.AutoFarmSpec.Text;

namespace Games.UI.Screens
{
    // docs/app/auto-fight-original.md#tự-đổi-nhẫn-luyện-ngục
    /// <summary>
    /// "Tự đổi nhẫn Luyện Ngục khi hỏng" của cửa sổ Tự động, phần thêm của bản làm lại: ngay trước gói bắt đầu và trước khi đi tìm quái,
    /// nhẫn đang đeo hỏng thì xin đeo nhẫn <see cref="AutoRing"/> chọn, chờ server đổi xong; hết nhẫn thì dừng tự động có lời.
    /// </summary>
    sealed class WorldRing
    {
        /// <summary>Lúc xin đổi nhẫn mà chưa thấy nhẫn mới; −1: không chờ.</summary>
        long _askedAt = -1;
        bool _probed;

        public WorldRing(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        AutoRingPlan Plan()
        {
            AutoState auto = Host._hud.State.Auto;
            int map = Host._view?.Map != null ? Host._view.Map.id : -1;
            return auto.SwapRing ? AutoRing.Plan(Host._character, map, auto.SwapUnlockedRing) : default;
        }

        bool Waiting(long now) => _askedAt >= 0 && now - _askedAt < FarmLoop.RingWaitMs;

        /// <summary>Sắp gửi gói bắt đầu: server xử lý theo thứ tự gói nên lúc nó kiểm nhẫn thì nhẫn mới đã đeo. Không có nhẫn thay thì để
        /// server từ chối bằng câu của nó.</summary>
        internal void BeforeStart(long now)
        {
            if (Waiting(now)) return;
            AutoRingPlan plan = Plan();
            _askedAt = plan.Need == AutoRingNeed.Swap && Host._character.Equip(plan.Slot) ? now : -1;
            _probed = false;
        }

        /// <summary>Vừa tự nối lại: lần xin trước lúc đứt có thể chưa tới server.</summary>
        internal void Rejoined() => _askedAt = -1;

        /// <summary>Một tick lúc tự động sắp đi tìm quái. True khi chưa được đi: đang chờ đổi nhẫn, hay vừa dừng tự động.</summary>
        internal bool Tick(long now)
        {
            AutoRingPlan plan = Plan();
            if (plan.Need == AutoRingNeed.None)
            {
                _askedAt = -1;
                return false;
            }
            if (Waiting(now))
            {
                if (_probed || now - _askedAt < FarmLoop.RingProbeMs) return true;
                _probed = true;
                Host.Game?.Services?.Network?.CheckAlive();
                return true;
            }
            if (_askedAt >= 0)
            {
                _askedAt = -1;
                Host.AutoFarm.StopWith(FarmText.RingNotSwapped, now);
                return true;
            }
            if (plan.Need == AutoRingNeed.Swap)
            {
                // Không gửi được là kết nối vừa đứt: đứng chờ, nối lại xong tự động chạy tiếp.
                if (Host._character.Equip(plan.Slot)) _askedAt = now;
                _probed = false;
                return true;
            }
            Host.AutoFarm.StopWith(plan.Need == AutoRingNeed.OnlyUnlocked ? FarmText.OnlyUnlockedRing(plan.Tier) : FarmText.NoRing(plan.Tier), now);
            return true;
        }
    }
}
