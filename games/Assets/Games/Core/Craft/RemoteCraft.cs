using System;
using System.Collections.Generic;
using Games.Core.Map;
using Games.Core.Net;

namespace Games.Core.Craft
{
    /// <summary>
    /// Nơi cửa sổ / menu Chế tạo lấy công thức và gửi lệnh chế: server (Online, <see cref="RemoteCraft"/>) hay nguồn giả của
    /// Games.Dev (Offline). Event chạy trên luồng gọi Pump (Unity: luồng chính); nguồn giả trả lời ngay.
    /// </summary>
    public interface ICraftService
    {
        /// <summary>Bảng công thức; null khi chưa có (Online: tới sau CraftList).</summary>
        IReadOnlyList<CraftRecipe>? Recipes { get; }

        /// <summary>Hỏi bảng công thức nếu chưa có hay chưa hỏi; false khi không gửi được.</summary>
        bool EnsureRecipes();

        /// <summary>Gửi một lệnh chế; false khi không gửi được (mất kết nối).</summary>
        bool Craft(int id, int times);

        /// <summary>Đã gửi Craft, chưa có kết quả hay lời từ chối.</summary>
        bool Waiting { get; }

        /// <summary>Mỗi khung (giây): hết hạn chờ sau một Notice thì báo <see cref="Refused"/>.</summary>
        void Tick(float dt);

        event Action RecipesChanged;
        event Action<CraftResultRow> Crafted;

        /// <summary>Lệnh chế bị từ chối: lời của server (Online lời đó đã hiện qua Notice).</summary>
        event Action<string> Refused;

        /// <summary>Lời của <see cref="Refused"/> đã hiện trên màn (Online: Notice của server qua RemoteWorld), cửa sổ không báo lại.</summary>
        bool RefusalShown { get; }

        /// <summary>Lời báo kèm một lần chế được (Offline; Online server gửi Notice).</summary>
        event Action<string> Said;
    }

    /// <summary>
    /// Chế tạo của chế độ Online (bước 6 của docs/remake/client-server-plan.md): CraftList 160 (hỏi một lần mỗi phiên, phải đứng
    /// gần Pháp sư) và Craft 161. Server trả CraftResult rồi Notice, CharacterInfo, BagSlots; không được thì chỉ Notice. Notice
    /// tới lúc đang chờ chỉ là lời từ chối khi CraftResult không về trong <see cref="CraftSpec.RejectWait"/> giây (thư thưởng boss
    /// cũng là Notice).
    /// </summary>
    public sealed class RemoteCraft : ICraftService
    {
        readonly Func<int, byte[], bool> _send;
        bool _asked, _listPending;
        string? _notice;
        float _noticeAge;

        /// <summary>Notice của server đã hiện qua RemoteWorld.</summary>
        public bool RefusalShown => true;

        public RemoteCraft(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteCraft(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.CraftList, f =>
            {
                _listPending = false;
                Recipes = CraftMessages.CraftList(f.Payload);
                RecipesChanged?.Invoke();
            });
            r.On(Opcodes.S2C.CraftResult, f =>
            {
                CraftResultRow v = CraftMessages.CraftResult(f.Payload);
                Answered();
                Crafted?.Invoke(v);
            });
            r.On(Opcodes.S2C.Notice, f =>
            {
                // Hỏi bảng bị từ chối (xa Pháp sư): hỏi lại ở lần sau.
                if (_listPending)
                {
                    _listPending = false;
                    _asked = false;
                }
                if (Waiting && _notice == null)
                {
                    _notice = WorldMessages.Notice(f.Payload);
                    _noticeAge = 0;
                }
            });
        }

        public IReadOnlyList<CraftRecipe>? Recipes { get; private set; }
        public bool Waiting { get; private set; }

        public event Action? RecipesChanged;
        public event Action<CraftResultRow>? Crafted;
        public event Action<string>? Refused;
        public event Action<string>? Said { add { } remove { } }

        void Answered()
        {
            Waiting = false;
            _notice = null;
        }

        public bool EnsureRecipes()
        {
            if (Recipes != null || _asked) return true;
            if (!_send(Opcodes.C2S.CraftList, Array.Empty<byte>())) return false;
            _asked = _listPending = true;
            return true;
        }

        public bool Craft(int id, int times)
        {
            if (id < 0 || id > ushort.MaxValue || times < 0 || times > ushort.MaxValue) return false;
            if (!_send(Opcodes.C2S.Craft, CraftMessages.Craft(id, times))) return false;
            Waiting = true;
            _notice = null;
            return true;
        }

        public void Tick(float dt)
        {
            if (!Waiting || _notice == null) return;
            _noticeAge += Math.Max(0, dt);
            if (_noticeAge < CraftSpec.RejectWait) return;
            string text = _notice;
            Answered();
            Refused?.Invoke(text);
        }

        /// <summary>Đăng xuất, mất kết nối: quên bảng và lần chờ của phiên cũ.</summary>
        public void Reset()
        {
            Recipes = null;
            _asked = _listPending = false;
            Answered();
        }
    }
}
