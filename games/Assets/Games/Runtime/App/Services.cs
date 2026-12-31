using Games.Core.Auth;
using Games.Core.Arena;
using Games.Core.AutoFarm;
using Games.Core.Battle.Net;
using Games.Core.Character;
using Games.Core.Clan;
using Games.Core.Common;
using Games.Core.Craft;
using Games.Core.Daily;
using Games.Core.Donate;
using Games.Core.Friends;
using Games.Core.Social;
using Games.Core.Lucky;
using Games.Core.Mail;
using Games.Core.Map;
using Games.Core.Market;
using Games.Core.Open;
using Games.Core.Players;
using Games.Core.Shop;
using Games.Core.Smith;
using Games.Core.Welfare;
using Games.UI.Specs;
using Games.Core.Boss;
using Games.Core.Ranking;
using UnityEngine;

namespace Games
{
    public sealed class Services
    {
        public IAuthService Auth { get; set; }

        /// <summary>Đăng nhập trên server (cùng đối tượng với <see cref="Auth"/>), để tự nối lại đăng nhập lại; null ở chế độ Offline.</summary>
        public RemoteAuthService RemoteAuth { get; private set; }

        /// <summary>Ô mã xác nhận của màn Đăng ký (server bật captcha); null ở chế độ Offline.</summary>
        public ICaptchaField RegisterCaptcha { get; set; }

        /// <summary>Ô mã xác nhận của màn Đăng nhập (server bật mã khi đăng nhập); null ở chế độ Offline.</summary>
        public ICaptchaField LoginCaptcha { get; set; }

        /// <summary>Thông báo ở màn Đăng nhập do trang quản trị đặt (server gửi sau Welcome); null ở chế độ Offline.</summary>
        public LoginNoticeBoard LoginNotice { get; set; }

        /// <summary>App nguy hiểm trong máy (server gửi danh sách sau Welcome, game-server/docs/rules/package-guard.md); null ở chế độ
        /// Offline.</summary>
        public PackageGuard Packages { get; set; }
        public Session Session { get; set; }
        public CharacterRecord Character { get; set; }
        public CharacterOptionSet CharacterOptions { get; set; } = CharacterOptionSet.Default();
        public ServerInfo Server { get; } = new ServerInfo { id = AppSpec.Server.Id, name = AppSpec.Server.Name };

        /// <summary>Chế độ đang chạy (Offline / Online) và server.</summary>
        public NetConfig Net { get; private set; } = new NetConfig();

        /// <summary>Kết nối tới server; null ở chế độ Offline.</summary>
        public NetSession Network { get; private set; }

        /// <summary>Bản đồ, quái, nhiệm vụ từ server (bước 2); null ở chế độ Offline.</summary>
        public RemoteWorld World { get; private set; }

        /// <summary>Nhiệm vụ ngày từ server (DailyQuest); null ở chế độ Offline. Trả nhiệm vụ thì báo qua <see cref="RemoteWorld.AnnounceCompleted"/>.</summary>
        public RemoteDaily Daily { get; private set; }

        /// <summary>Nhân vật, túi đồ từ server (bước 3); null ở chế độ Offline.</summary>
        public RemoteCharacter RemoteCharacter { get; private set; }

        /// <summary>Người chơi khác, chat, khu, đồ trên đất từ server (bước 5); null ở chế độ Offline.</summary>
        public RemotePlayers Players { get; private set; }

        /// <summary>Phúc lợi từ server (bước 6: mã quà tặng); null ở chế độ Offline.</summary>
        public RemoteWelfare Welfare { get; private set; }

        /// <summary>Hòm thư và Chợ trời từ server (bước 6); null ở chế độ Offline.</summary>
        public RemoteMailMarket MailMarket { get; private set; }
        /// <summary>Bảng xếp hạng từ server (bước 6); null ở chế độ Offline.</summary>
        public RemoteRanking Ranking { get; private set; }
        /// <summary>Boss thế giới từ server (Bạch Hổ: máu chung, bảng công trạng); null ở chế độ Offline.</summary>
        public RemoteBoss Boss { get; private set; }
        /// <summary>Cửa hàng NPC từ server (bước 3: OpenShop, Buy, Sell); null ở chế độ Offline.</summary>
        public RemoteShop Shop { get; private set; }
        /// <summary>Đập trứng, mở rương trên server (bước 6); null ở chế độ Offline.</summary>
        public RemoteOpen Open { get; private set; }
        /// <summary>Bạn bè và chat riêng từ server (bước 6); null ở chế độ Offline.</summary>
        public RemoteFriends Friends { get; private set; }
        /// <summary>Xem thông tin, Chặn chat, Báo cáo người chơi khác (Online); null ở Offline.</summary>
        public RemoteSocial Social { get; private set; }
        /// <summary>Online: Lật hình may mắn của cửa sổ Sự kiện (bước 6). Offline: null.</summary>
        public RemoteLuckyFlip LuckyFlip { get; private set; }
        /// <summary>Online: giờ tự động (gói Auto, AutoStatus). Offline: null (nguồn giả của Games.Dev).</summary>
        public RemoteAuto Auto { get; private set; }
        /// <summary>Pháp sư trên server (bước 6: nâng cấp, luyện đá, tách đá, chuyển hoá); null ở chế độ Offline.</summary>
        public RemoteSmith Smith { get; private set; }
        /// <summary>Chế tạo ở Pháp sư trên server (bước 6); null ở chế độ Offline.</summary>
        public RemoteCraft Craft { get; private set; }
        /// <summary>Lời mời khiêu chiến ở Đấu Trường (game-server/docs/rules/arena.md); null ở chế độ Offline.</summary>
        public RemoteDuel Duel { get; private set; }
        /// <summary>Cửa sổ "Trận đang diễn ra" và xem trận (game-server/docs/rules/arena.md#xem-trận); null ở chế độ Offline.</summary>
        public IArenaWatch ArenaWatch { get; private set; }
        /// <summary>Đấu Trường xếp hạng: tab "Đấu", hàng chờ, ghép trận (game-server/docs/rules/arena.md#đấu-trường-xếp-hạng); null ở Offline.</summary>
        public RemoteArenaRanked ArenaRanked { get; private set; }
        /// <summary>Sứ quân trên server (game-server/docs/rules/clan.md); null ở chế độ Offline (nguồn giả <see cref="OfflineMocks.Clan"/>).</summary>
        public RemoteClan Clan { get; private set; }
        /// <summary>Trận đấu trên server (bước 4); null ở chế độ Offline.</summary>
        public RemoteBattleSession Battle { get; private set; }
        /// <summary>Nút Nạp Kim trên HUD (game-server/docs/rules/donate.md#nút-nạp-kim-trong-game); null ở chế độ Offline (nút ẩn).</summary>
        public RemoteDonate Donate { get; private set; }
        /// <summary>Mốc tiêu Kim (game-server/docs/rules/spend.md); null ở chế độ Offline (tab Mốc tiêu ẩn).</summary>
        public Games.Core.Spend.RemoteSpend Spend { get; private set; }
        /// <summary>Mốc nạp (gói 271, như Mốc tiêu); null ở chế độ Offline (tab Mốc nạp ẩn).</summary>
        public Games.Core.Spend.RemoteSpend Topup { get; private set; }
        /// <summary>Mã giới thiệu (game-server/docs/rules/referral.md); null ở chế độ Offline (tab Giới thiệu ẩn).</summary>
        public Games.Core.Referral.RemoteReferral Referral { get; private set; }
        /// <summary>Tranh Bá Sứ Quân (giao thức 18): trạng thái, bảng xếp hạng.</summary>
        public Games.Core.ClanWar.RemoteClanWar ClanWar { get; private set; }
        /// <summary>Kho đồ ở NPC (game-server/docs/rules/stash.md); null ở chế độ Offline.</summary>
        public Games.Core.Stash.RemoteStash Stash { get; private set; }
        /// <summary>Thập Nhị Ải (game-server/docs/rules/trials.md); null ở chế độ Offline.</summary>
        public Games.Core.Trials.RemoteTrials Trials { get; private set; }
        /// <summary>Khoá đồ (game-server/docs/rules/pin-lock.md); null ở chế độ Offline.</summary>
        public Games.Core.PinLock.RemotePinLock PinLock { get; private set; }
        /// <summary>Bảo mật tài khoản (game-server/docs/rules/security.md); null ở chế độ Offline (mục Bảo mật ẩn).</summary>
        public Games.Core.Security.RemoteSecurity Security { get; private set; }
        /// <summary>Đổi tên, Ngoại hình trả tiền (Menu › Nhân vật); null ở chế độ Offline (hai cửa sổ báo chưa nối máy chủ).</summary>
        public Games.Core.Profile.RemoteProfile Profile { get; private set; }
        /// <summary>Sự kiện Noel (game-server/docs/rules/snow.md); null ở chế độ Offline (không có NPC của sự kiện).</summary>
        public Games.Core.Snow.RemoteSnow Snow { get; private set; }
        /// <summary>Kiểm tra thiết bị (game-server/docs/rules/device.md); null ở Offline, Editor, bản Development và bản Dev.</summary>
        public Games.Core.Device.RemoteDevice Device { get; private set; }

        /// <summary>Nguồn giả của chế độ Offline (Games.Dev); các ô null khi bản build không có Games.Dev.</summary>
        public OfflineMocks Offline { get; set; } = new OfflineMocks();

        /// <summary>Nguồn dữ liệu HUD: Online là <see cref="RemoteWorldSource"/> (phần chưa nối dùng <see cref="OfflineMocks.World"/>),
        /// Offline là <see cref="OfflineMocks.World"/>. GameApp đặt khi dựng dịch vụ.</summary>
        public IWorldDataSource WorldData { get; set; }

        /// <summary>Trận: Online theo server (<see cref="RemoteBattleSource"/>), Offline là <see cref="OfflineMocks.Battle"/>.</summary>
        public IBattleSource BattleSource { get; set; }

        public Services(IAuthService auth) => Auth = auth;

        /// <summary>
        /// Dựng dịch vụ theo chế độ (docs/remake/client-server-plan.md). Offline: tài khoản lưu trên máy và dữ liệu giả.
        /// Online: đăng nhập, tạo nhân vật (bước 1), bản đồ, vị trí, quái, NPC, nhiệm vụ (bước 2), chỉ số, túi đồ, đồ mặc
        /// (bước 3), trận đấu (bước 4), người chơi khác, chat, khu, đồ trên đất (bước 5), mã quà tặng (bước 6) trên server; các hệ thống còn lại vẫn giả cho tới các bước sau.
        /// </summary>
        public static Services Create(NetConfig net, int fakeNetworkDelayMs, bool relaxed)
        {
            Services services;
            if (net.Mode == NetMode.Online)
            {
                var network = new NetSession(net.Uri);
                // RemoteWorld, RemoteDaily đăng ký gói trước EnterGame: server gửi Map, Mobs, Quests, DailyQuest liền sau EnterResult.
                services = new Services(null)
                {
                    Network = network, World = new RemoteWorld(network.Client), Daily = new RemoteDaily(network.Client),
                    RemoteCharacter = new RemoteCharacter(network.Client),
                    Players = new RemotePlayers(network.Client), Welfare = new RemoteWelfare(network.Client), Shop = new RemoteShop(network.Client),
                    Open = new RemoteOpen(network.Client),
                    Friends = new RemoteFriends(network.Client),
                    Social = new RemoteSocial(network.Client),
                    LuckyFlip = new RemoteLuckyFlip(network.Client),
                    Auto = new RemoteAuto(network.Client),
                    Smith = new RemoteSmith(network.Client),
                    Craft = new RemoteCraft(network.Client),
                    Duel = new RemoteDuel(network.Client),
                    ArenaWatch = new RemoteArenaWatch(network.Client),
                    ArenaRanked = new RemoteArenaRanked(network.Client),
                    Ranking = new RemoteRanking(network.Client),
                    Boss = new RemoteBoss(network.Client),
                    Donate = new RemoteDonate(network.Client),
                    Spend = new Games.Core.Spend.RemoteSpend(network.Client, Games.Core.Spend.SpendKind.Spend),
                    Topup = new Games.Core.Spend.RemoteSpend(network.Client, Games.Core.Spend.SpendKind.Topup),
                    Referral = new Games.Core.Referral.RemoteReferral(network.Client),
                    ClanWar = new Games.Core.ClanWar.RemoteClanWar(network.Client),
                    Stash = new Games.Core.Stash.RemoteStash(network.Client),
                    Trials = new Games.Core.Trials.RemoteTrials(network.Client, () => GameClock.UnscaledTimeAsDouble),
                    PinLock = new Games.Core.PinLock.RemotePinLock(network.Client),
                    Security = new Games.Core.Security.RemoteSecurity(network.Client),
                    Profile = new Games.Core.Profile.RemoteProfile(network.Client),
                    Snow = new Games.Core.Snow.RemoteSnow(network.Client),
                    Clan = new RemoteClan(network.Client),
                };
                services.Daily.Completed += services.World.AnnounceCompleted;
                RemoteCharacter character = services.RemoteCharacter;
                services.Battle = new RemoteBattleSession(network.Client, () => character.Info);
                RemoteArenaRanked arenaRanked = services.ArenaRanked;
                services.Battle.UseArena(arenaRanked);
                // Ở chiến trường Tranh Bá mọi DuelStart là trận người khác kéo vào (Tàn Sát không có lời mời): không bỏ, mở ngay.
                RemotePlayers players = services.Players;
                services.Battle.IsForced = _ => Games.Core.ClanWar.ClanWarRules.OnField(players.Map);
                // Giờ nhận gói cùng đồng hồ với khung Tranh Bá (GameClock đóng băng được ở chơi thử/ảnh mẫu).
                services.ClanWar.Now = () => GameClock.UtcNowMs;
                // Ghi nhớ máy: đăng nhập xong thì giữ mã ghi nhớ thay mật khẩu (games/README.md#ghi-nhớ-đăng-nhập).
                services.Auth = services.RemoteAuth = new RemoteAuthService(network.Client, services.Server.id, new PrefsLoginTokens())
                {
                    DeviceId = PrefsLoginTokens.DeviceId(),
                };
                services.RegisterCaptcha = services.RemoteAuth.RegisterCaptcha;
                services.LoginCaptcha = services.RemoteAuth.LoginCaptcha;
                services.LoginNotice = new LoginNoticeBoard(network.Client);
                services.Packages = new PackageGuard(network.Client, PackageProbe.Installed);
                services.Device = DeviceChecks.Create(network.Client);
                services.MailMarket = new RemoteMailMarket(new RemoteMail(network.Client), new RemoteMarket(network.Client), services.RemoteCharacter);
            }
            else
            {
                services = Local(fakeNetworkDelayMs, relaxed);
            }
            services.Net = net;
            Debug.Log($"Chế độ: {net}");
            return services;
        }

        public static Services Local(int fakeNetworkDelayMs, bool relaxed)
        {
            var store = new FileAccountStore();
            Debug.Log($"Tài khoản chạy thử lưu ở {store.FilePath}");
            if (relaxed) Debug.LogWarning("Chế độ thử giao diện đang bật (GameApp.skipValidation): mọi kiểm tra đăng ký/đăng nhập/tạo nhân vật bị bỏ qua.");
            return new Services(new LocalAuthService(store, fakeNetworkDelayMs) { Relaxed = relaxed });
        }
    }
}
