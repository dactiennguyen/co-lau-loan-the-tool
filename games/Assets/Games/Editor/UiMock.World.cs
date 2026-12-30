using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Map;
using Games.UI.Screens;
using UnityEngine;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        static readonly Dictionary<string, string> MapNames = new Dictionary<string, string>
        {
            { "M1", "Làng Thanh Khê" }, { "M4", "Hồng Giang" }, { "M7", "Nguyệt Đàm" }, { "M8", "Bạch Nham" },
            { "M11", "Tiên Cốc" }, { "M12", "Tam Khê" }, { "M15", "Cổng Luyện Ngục" }, { "M18", "Luyện Ngục 1" },
            { "M19", "Luyện Ngục 2" }, { "M20", "Luyện Ngục 3" }, { "M21", "Luyện Ngục 4" }, { "M24", "Hang Bạch Hổ" },
            { "M25", "Rìa Hồng Giang" }, { "M29", "Đấu Trường" }, { "M32", "Chiến Trường Tranh Bá" }, { "M33", "Vạn Độc Trạch" }, { "M34", "Bích Hải Đảo" },
        };

        static readonly (int type, uint id, string name, int x, int y)[] M1Places =
        {
            (MapPlace.Npc, 102, "Già Làng Trần Bá", 352, 608), (MapPlace.Npc, 111, "Đội Trưởng Lê Dũng", 1183, 704),
            (MapPlace.Npc, 129, "Thành Chủ Nguyễn Khang", 1488, 448), (MapPlace.Npc, 103, "Thợ May Bà Tư", 716, 640),
            (MapPlace.Npc, 106, "Lái Buôn Hai Lộc", 592, 448), (MapPlace.Npc, 161, "Thợ Rèn Lão Thiết", 728, 544),
            (MapPlace.Npc, 104, "Chủ Chợ Ngọc Nga", 931, 576), (MapPlace.Portal, 1010, "Cổ Phong", 50, 368),
            (MapPlace.Portal, 1013, "Lạc Cốc", 4976, 368), (MapPlace.Portal, 1015, "Vân Sơn", 4976, 688),
        };

        static bool _selfOpened;
        const int PetModeSearch = 20000, PetModeAfter = 3;
        const float PetFrameSeconds = 1f / 60;

        public static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : Path.GetFullPath("../game-server/data/maps");

        static async Task<bool> WorldAt(GameApp app, LocalAuthService auth, string spec)
        {
            string[] parts = spec.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return false;
            var values = new Dictionary<string, float>();
            foreach (string part in parts.Skip(1))
            {
                string[] kv = part.Split('=');
                if (kv.Length != 2 || !float.TryParse(kv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v))
                    throw new ArgumentException("world: cần khoá=số, gặp " + part);
                values[kv[0]] = v;
            }
            string file = Path.Combine(MapsDir(), parts[0] + ".bin");
            if (!File.Exists(file)) throw new FileNotFoundException("Không có lưới bản đồ (npm run export:maps)", file);
            var layout = MapLayout.ReadFile(File.ReadAllBytes(file));
            var map = new MapData
            {
                id = int.TryParse(parts[0].Substring(1), out int mapId) ? mapId : 1,
                name = MapNames.TryGetValue(parts[0], out string n) ? n : parts[0],
                width = layout.cols * MapSpec.ServerTile,
                height = layout.rows * MapSpec.ServerTile,
                x = values.TryGetValue("x", out float x) ? (int)x : 200,
                y = values.TryGetValue("y", out float y) ? (int)y : 0,
                layout = layout,
            };
            if (parts[0] == "M1")
                foreach ((int type, uint id, string name, int x, int y) p in M1Places) map.places.Add(new MapPlace { type = p.type, id = p.id, name = p.name, x = p.x, y = p.y });
            AddMorePlaces(parts[0], map);

            await SignIn(app, auth);
            app.Character = new CharacterRecord { name = "testchar", level = 15, serverId = app.Server.id, element = 1 };
            if (values.TryGetValue("gender", out float g)) app.Character.appearance.gender = (int)g;
            if (values.TryGetValue("face", out float fc)) app.Character.appearance.face = (int)fc;
            if (values.TryGetValue("hat", out float hat)) app.Character.hat = (int)hat;
            if (values.TryGetValue("cloth", out float cloth)) app.Character.clothing = (int)cloth;
            if (values.TryGetValue("weapon", out float weapon)) app.Character.weapon = (int)weapon;
            app.Character.hideHat = values.TryGetValue("hidehat", out float hh) && hh != 0;
            if (values.TryGetValue("hair", out float hr)) app.Character.appearance.hair = (int)hr;
            if (values.TryGetValue("haircolor", out float hc)) app.Character.appearance.hairTint = (int)hc;
            if (values.TryGetValue("skin", out float sk)) app.Character.appearance.skin = (int)sk;
            if (values.TryGetValue("plus", out float plus)) app.Character.weaponLevel = (int)plus;
            if (values.TryGetValue("wel", out float wel)) app.Character.weaponElement = (int)wel;
            if (values.TryGetValue("tag", out float tag))
                app.Character.clan = new ClanTag
                {
                    id = 1, name = "SuQuanA", icon = (int)tag,
                    role = values.TryGetValue("role", out float role) ? (int)role : 0,
                    honor = values.TryGetValue("honor", out float honor) && honor != 0,
                };
            if (values.TryGetValue("wing", out float wing)) app.Character.wing = (int)wing;
            if (values.TryGetValue("costume", out float costume)) app.Character.costume = (int)costume; // mã tấm, 140700…140900
            if (values.TryGetValue("aura", out float aura)) app.Character.aura = (int)aura;
            if (values.TryGetValue("pet", out float pet)) app.Character.pet = (int)pet;
            // Danh hiệu trên đầu (docs/app/character-sprites.md#danh-hiệu-trên-đầu): title=726 cho mình, ptitle=N cho người khác (bắt đầu từ danh hiệu thứ N trong 16 cái). pcostume=1: người khác mặc cải trang.
            if (values.TryGetValue("title", out float title)) app.Character.title = (int)title;
            Games.Dev.WorldPoses.SetPlayers(values.TryGetValue("players", out float players) ? (int)players : 0,
                values.TryGetValue("ptitle", out float ptitle) ? (int)ptitle : 0, values.TryGetValue("pcostume", out float pcostume) && pcostume != 0,
                values.TryGetValue("pclan", out float pclan) && pclan != 0);
            WorldScreen screen = app.Get<WorldScreen>();
            if (_selfOpened)
            {
                ((WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen)).CloseAll();
                _selfOpened = false;
            }
            screen.Enter(MapPacket.Write(map));
            screen.LookAt(values.ContainsKey("cx") && values.ContainsKey("cy") ? new Vector2(values["cx"], values["cy"]) : (Vector2?)null);
            app.Show<WorldScreen>();
            if (values.TryGetValue("run", out float run))
            {
                await Task.Delay(100);
                Games.Dev.WorldPoses.Run(screen, run > 0);
            }
            // climb=0…3: bước leo thang (act 5) của nhân vật.
            if (values.TryGetValue("climb", out float climb))
            {
                await Task.Delay(100);
                Games.Dev.WorldPoses.Climb(screen, (int)climb);
            }
            if (values.TryGetValue("petticks", out float petTicks))
            {
                await Task.Delay(100);
                int dir = values.TryGetValue("petdir", out float pd) ? (int)pd : 0;
                Games.Dev.WorldPoses.PetFollow(screen, (int)petTicks, dir);
            }
            // snow=1: Cây Thông Noel của sự kiện đứng chỗ mặc định (M1); snowx, snowy: thử chỗ chân khác; mobgap: số ô quái
            // không vào gần (mặc định 3).
            if (values.TryGetValue("snow", out float snow) && snow != 0)
                screen.View.SetEventNpc(new MapPlace
                {
                    type = MapPlace.Npc, id = 900, name = "Cây Thông Noel", x = values.TryGetValue("snowx", out float sx) ? (int)sx : 512,
                    y = values.TryGetValue("snowy", out float sy) ? (int)sy : 672,
                }, values.TryGetValue("mobgap", out float gap) ? (int)gap : 3);
            // snowtalk=1: hộp thoại của Cây Thông Noel như server gửi ([snow_event.npc], labels của world.toml).
            if (values.TryGetValue("snowtalk", out float talk) && talk != 0)
                screen.View.Entities.ShowSay(900, "Cây Thông Noel", "Giáng Sinh an lành! Đem nguyên liệu Noel tới đây chế hộp\nquà, rồi cùng đắp Người Tuyết nhé.",
                    new[] { "Chế tạo hộp quà", "Quà mốc sử dụng hộp", "Đắp Người Tuyết", "Hướng dẫn", "Đóng" }.Select((l, i) => new NpcRow((byte)i, l)).ToArray());
            // boss=1: Thủ Lĩnh Sơn Tặc của server cạnh nhân vật (hệ Hỏa 1, cờ boss); đứng xa ô (71, 7) kẻo chồng lên con có sẵn của bản đồ.
            if (values.TryGetValue("boss", out float boss) && boss != 0)
                screen.View.Entities.SetServerMobs(new[]
                {
                    new MobInfo { Spawn = 34, MobId = 85, Name = "Thủ Lĩnh Sơn Tặc", Level = 11, Element = 1, Sprite = 100070, Boss = true, X = map.x + 96, Y = map.y + 32, State = MobState.Fighting },
                });
            if (values.TryGetValue("mobs", out float mobsOn) && mobsOn != 0 && MoreMobs.TryGetValue(parts[0], out MobInfo[] more))
                screen.View.Entities.SetServerMobs(more);
            if (values.TryGetValue("petjump", out float petJump))
            {
                await Task.Delay(100);
                Games.Dev.WorldPoses.PetJump(screen, (int)petJump, PetFrameSeconds);
            }
            if (values.TryGetValue("petmode", out float petMode))
            {
                await Task.Delay(100);
                int got = Games.Dev.WorldPoses.PetUntil(screen, (int)petMode, PetModeSearch, PetModeAfter);
                Debug.Log("[mock] pet mode " + (int)petMode + " after " + got + " ticks");
            }
            if (values.TryGetValue("self", out float self) && self != 0)
            {
                await Task.Delay(100);
                var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
                hud.Open("self");
                _selfOpened = true;
            }
            // auto=1: mở cửa sổ Tự động, danh sách quái lấy từ quái đang có trên bản đồ (WorldAuto.MobChoices).
            if (values.TryGetValue("auto", out float autoWin) && autoWin != 0)
            {
                await Task.Delay(100);
                var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
                hud.Open("auto");
                _selfOpened = true;
                // auto=2: cuộn khung danh sách quái xuống cuối (khung chỉ vừa 4 dòng).
                if (autoWin >= 2)
                    foreach (UnityEngine.UI.ScrollRect sr in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.ScrollRect>())
                        if (sr.name == "MobList") sr.verticalNormalizedPosition = 0;
            }
            if (values.ContainsKey("quest") || values.ContainsKey("ladcol"))
            {
                await Task.Delay(100);
                MapExtras(screen, values);
            }
            return true;
        }
    }
}
