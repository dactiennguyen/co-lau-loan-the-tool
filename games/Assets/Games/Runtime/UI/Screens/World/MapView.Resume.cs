using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Map;
using UnityEngine;

namespace Games.UI.Screens
{
    // docs/app/battle-transition.md#hết-trận-và-về-bản-đồ
    /// <summary>
    /// Về bản đồ sau trận mà không dựng lại cảnh: ô nền, NPC, cổng, hình quái, hình người khác, thú cưng, hòm trên đất giữ nguyên;
    /// <see cref="Resume"/> đưa phần còn lại về đúng như cảnh vừa dựng.
    /// </summary>
    sealed partial class MapView
    {
        /// <summary>Nguồn dữ liệu lúc dựng: người chơi khác của cảnh này đọc từ nó.</summary>
        IWorldDataSource _source;
        /// <summary>Quái của cảnh này theo gói Mobs của server (Online), không phải dữ liệu có sẵn.</summary>
        bool _serverMobs;
        /// <summary>Số bước của các thân trước (<see cref="SpawnHero"/> thay thân): hình nhân vật đếm bước liền mạch qua các lần về từ trận.</summary>
        long _stepBase;

        /// <summary>Nút gốc của cảnh (con của khung bản đồ trên màn).</summary>
        internal RectTransform Root => _viewport;

        long HeroSteps() => _stepBase + (Body != null ? Body.Steps : 0);

        /// <summary>
        /// Nhân vật đứng ở chỗ ghi trong <see cref="Map"/> với dáng, hướng của <paramref name="pose"/>, trên một thân mới: không còn
        /// phím đang giữ, đà nhảy, nhát chém dở của thân trước.
        /// </summary>
        void SpawnHero(ReturnPose pose)
        {
            (float feetX, float feetY) = MapSpawn.Feet(Map.x, Map.y);
            Feet = new Vector2(feetX, feetY);
            if (Map.layout == null) return;
            if (Body != null) _stepBase += Body.Steps;
            Body = PlatformBody.Spawn(Map.layout, Feet.x, Feet.y, pose.StartState);
            Body.FacingRight = pose.FacingRight;
            Body.BeforeStep = WorldTick;
            Body.AfterStep = HeroStepped;
            Body.WalkDone = WalkDone;
            Body.Sound = MapSounds.Play;
        }

        /// <summary>
        /// Cảnh này còn dùng lại được cho màn đang hiện: nút gốc còn sống dưới <paramref name="viewport"/>, cùng nguồn dữ liệu và cùng
        /// kiểu quái (của server hay có sẵn) như lúc dựng. Không thì màn dựng cảnh mới.
        /// </summary>
        internal bool Fits(Transform viewport, IWorldDataSource world, bool serverMobs) =>
            _viewport != null && _viewport.parent == viewport && ReferenceEquals(_source, world) && _serverMobs == serverMobs;

        /// <summary>
        /// Màn bản đồ hiện lại sau trận trên cùng bản đồ. Làm lại những gì có thể đã đổi lúc cảnh khuất, phần còn lại về như cảnh vừa dựng:
        /// <list type="bullet">
        /// <item>Nhân vật: chỗ đứng ghi trong <see cref="Map"/> (màn ghi lúc rời trận), dáng và hướng lúc vào trận (<paramref name="pose"/>).</item>
        /// <item>Quái: con vừa đánh thôi tư thế đánh; Online thì theo gói Mobs mới nhất (<paramref name="serverMobs"/>): con chết ẩn, con hồi
        /// sinh hiện, boss ra ô khác dựng lại, con không còn thì bỏ. Con còn lại đi tiếp từ chỗ đang đứng.</item>
        /// <item>Người chơi khác: lần vẽ kế tiếp so lại với nguồn (<see cref="MapPlayerLayer.Resume"/>).</item>
        /// <item>Hòm trên đất giữ nguyên; màn so lại với danh sách của server ngay sau đó (<c>WorldGround.Sync</c>). Hòm hết giờ lúc khuất
        /// mất ở tick đầu.</item>
        /// <item>Bỏ mục tiêu, cổng đang đứng, bóng chat, hộp thoại NPC, hàm bắt nút NPC của màn (màn gắn lại như với cảnh mới).</item>
        /// <item>Màu nền theo giờ trong ngày lúc này.</item>
        /// </list>
        /// </summary>
        public void Resume(IReadOnlyList<MobInfo> serverMobs, ReturnPose pose = null)
        {
            pose ??= new ReturnPose();
            EndFight();
            ForgetTargets();
            Entities.Resume();
            if (serverMobs != null) Entities.SetServerMobs(serverMobs);
            DropBubbles();
            SpawnHero(pose);
            _heroSmooth.Reset();
            _cameraSmooth.Reset();
            _heroBob = new WingBob();
            if (_hero != null) _hero.FacingRight = Body?.FacingRight ?? pose.FacingRight;
            PoseHero();
            Players.Resume();
            _questArrowClock = -1;
            TintBackdrop(DayNight.BackdropTint(GameClock.UtcNowMs, HudPrefs.TimeOfDay, true));
        }

        /// <summary>Không còn mục tiêu, nhát chém, đường tự đi tới hòm hay NPC, cổng đang đứng: như cảnh vừa dựng.</summary>
        void ForgetTargets()
        {
            if (TargetNpc != null) TargetNpc.Selected = false;
            TargetNpc = null;
            Target = -1;
            TargetPlayer = -1;
            TargetDrop = null;
            _manualTarget = false;
            _walkDrop = null;
            _walkStuckX = _walkStuck = 0;
            _attackBox = default;
            _boxSteps = -1;
            _swingHit = false;
            _swingPrefer = -1;
            _swingAccepts = null;
            GateNear = null;
            PlaceFocus();
            PlaceDropFocus();
        }

        void DropBubbles()
        {
            if (_heroBubble != null && _heroBubble.Root != null) Discard(_heroBubble.Root.gameObject);
            _heroBubble = null;
            foreach (ChatBubbleView v in _playerBubbles.Values)
                if (v.Root != null) Discard(v.Root.gameObject);
            _playerBubbles.Clear();
        }

        static void Discard(GameObject node)
        {
            if (Application.isPlaying) Object.Destroy(node);
            else Object.DestroyImmediate(node);
        }
    }
}
