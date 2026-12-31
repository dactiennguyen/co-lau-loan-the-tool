using System;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Dev;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEngine;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static readonly string[] BattleScreens =
        {
            "battle-vs", "battle-vs-wing", "battle-vs-big", "battle", "battle-map:17", "battle:50", "battle-swap:1", "battle-swap:2", "battle-clear:3", "battle-fall:2", "battle-mobturn",
            "battle-number", "battle-win", "battle-lose", "battle-turn", "battle-turnshift", "battle-skills", "battle-cast:12", "battle-cast:24", "battle-roundtrip",
            "battle-bag", "battle-bag:1", "battle-bag-use", "battle-settings", "battle-settings-sound", "battle-settings-mute", "battle-chat", "battle-wfx:15:4", "battle-wfx:16:2", "battle-wfx:6:1",
            "battle-attack:2", "battle-attack:14", "battle-attack:40", "battle-mobattack:3", "battle-mobattack:5", "battle-miss:6",
            "battle-resize", "battle-sword:12", "battle-sword:20", "battle-sword:45",
            "battle-rage-attack:3", "battle-rage-attack:8", "battle-rage-attack:11", "battle-dead:5", "battle-dead:14",
            "battle-pvp:0", "battle-pvp-costume:0", "battle-pvp-attack:14", "battle-wing-attack:14", "battle-wing-hurt:12", "battle-wing-cast:6",
            "battle-surrender", "battle-surrender:1", "battle-surrender:2", "battle-hpbonus:0", "battle-hpbonus:1", "battle-hpbonus:4",
            "battle-power-full:0", "battle-power-full:1", "battle-mana-full", "battle-mana-cue:2", "battle-mana-cue:15", "battle-watch",
            "battle-trial:0", "battle-trial:1", "battle-trial:2", "battle-trial:3", "battle-trial:4",
            "battle-tower:1", "battle-tower:2", "battle-tower:3", "battle-tower:4", "battle-tower:5", "battle-tower:6",
            "battle-tower:7", "battle-tower:8", "battle-tower:9", "battle-tower:10", "battle-tower:11", "battle-tower:12",
            "battle-revive:2", "battle-revive:12", "battle-revive-me:2", "battle-revive-me:12",
        };

        const int BattleSeed = 7, BattlePeachSeed = 1, BattlePeachRoom = 10;
        const string BattleWorld = "M1+cx=0+cy=230+x=110+y=320+gender=1", VsWing = "+wing=130100";
        const string VsBigWeapon = "+weapon=88900";
        static readonly (string name, int level, int sprite) VsBigMob = ("Chằn Tinh", 75, 102410);

        static async Task<bool> BattleAt(GameApp app, LocalAuthService auth, string name)
        {
            string[] parts = name.Split(':');
            int arg = parts.Length > 1 && int.TryParse(parts[1], out int a) ? a : 0;
            if (parts[0] == "battle-vs" || parts[0] == "battle-vs-wing" || parts[0] == "battle-vs-big")
            {
                await WorldAt(app, auth, parts[0] == "battle-vs-wing" ? BattleWorld + VsWing : parts[0] == "battle-vs-big" ? BattleWorld + VsBigWeapon : BattleWorld);
                await Task.Delay(100);
                // battle-vs-big: quái to (Chằn Tinh 286, tấm 102410) và vũ khí dài (Đại Đao Yển Nguyệt 88900): chữ của hai tấm không bị hình đè.
                if (parts[0] == "battle-vs-big" && app.Get<WorldScreen>().View?.Entities?.Mobs is { Count: > 0 } mobs)
                {
                    var kind = mobs[0].Kind;
                    (string name, int level, int sprite, int mapSprite, int iq) was = (kind.name, kind.level, kind.sprite, kind.mapSprite, kind.iq);
                    // Loại quái dùng chung cho cả lượt chụp: trả lại sau ảnh này để cảnh sau vẫn là quái của bản đồ.
                    AfterShot.Add(() => (kind.name, kind.level, kind.sprite, kind.mapSprite, kind.iq) = was);
                    kind.name = VsBigMob.name;
                    kind.level = VsBigMob.level;
                    kind.sprite = VsBigMob.sprite;
                    kind.mapSprite = -1;
                    kind.iq = 1;
                }
                if (!BattlePoses.Fight(app.Get<WorldScreen>(), 0, arg > 0 ? arg : 30)) throw new InvalidOperationException("Không vào được hộp đối đầu");
                return true;
            }
            if (parts[0] == "battle-roundtrip")
            {
                await WorldAt(app, auth, BattleWorld);
                await Task.Delay(100);
                string problem = BattlePoses.RoundTrip(app, app.Get<WorldScreen>(), 0, 30000);
                if (problem != null) throw new InvalidOperationException(problem);
                await Task.Delay(100);
                return true;
            }
            await SignIn(app, auth);
            app.Character = new CharacterRecord { name = "testchar", level = 15, serverId = app.Server.id, element = 1 };
            app.Character.appearance.gender = 1;
            if (parts[0].StartsWith("battle-wing")) app.Character.wing = BattleWing;
            if (parts[0] == "battle-wfx")
            {
                app.Character.weapon = parts.Length > 3 && int.TryParse(parts[3], out int sheet) ? sheet : BattleWfxWeapon;
                app.Character.weaponLevel = arg;
                app.Character.weaponElement = parts.Length > 2 && int.TryParse(parts[2], out int el) ? el : 0;
            }
            BattleScreen s;
            Vector2Int size = Size();
            int stageWidth = Games.UI.StageSize.Of(size.x, size.y).w;
            int seed = parts[0] == "battle-gem" && parts.Length > 3 && int.TryParse(parts[3], out int sd) ? sd : parts[0] == "battle-fill" ? BattlePeachSeed : BattleSeed;
            if (parts[0] == "battle-resize") stageWidth = (int)Games.UI.Specs.HudStageSpec.Width;
            bool watch = parts[0] == "battle-watch";
            Games.Dev.MockPlayers.Costumes = parts[0] == "battle-pvp-costume";
            if (parts[0] == "battle-trial")
            {
                MockTrialBattle(app, stageWidth, arg);
                return true;
            }
            if (parts[0] == "battle-tower")
            {
                MockTower(app, stageWidth, arg);
                return true;
            }
            // battle-mob:TẤM:BẢN ĐỒ[:BƯỚC]: quái vẽ mới (tấm trận TẤM) trên nền trận của bản đồ; có BƯỚC thì quái đánh, chụp sau BƯỚC nhịp.
            bool mob = parts[0] == "battle-mob";
            int mobMap = mob && parts.Length > 2 && int.TryParse(parts[2], out int mm) ? mm : 0;
            BattleTarget mobTarget = mob ? new BattleTarget { MobId = "mob0", Name = "Quái " + arg, Level = 250, Sprite = arg, Element = 1 } : null;
            s = BattlePoses.Open(app, seed, stageWidth, mobTarget, parts[0] == "battle" && arg > 0 ? arg : BattleLayoutSpec.BoardScaleDefault,
                parts[0].StartsWith("battle-pvp") || watch ? BattlePoses.Rival() : null, watch ? BattlePoses.Rival(1) : null,
                parts[0] == "battle-map" ? arg : mobMap);
            await Task.Delay(50);
            bool Input(BattleFlow f) => f.State == BattleState.Input && f.AcceptsInput;
            switch (parts[0])
            {
                case "battle":
                case "battle-map": // nền trận của một bản đồ: battle-map:17
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 40);
                    break;
                case "battle-mob":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    if (parts.Length > 3 && int.TryParse(parts[3], out int mobSteps))
                    {
                        BattlePoses.Attack(s, 1, 0);
                        BattlePoses.Step(s, mobSteps);
                    }
                    break;
                case "battle-watch":
                    // Xem trận (ảnh DT1 xem-tran): chỉ nút Thoát, nền khán đài, hai bên là người chơi khác; không nhận nước.
                    Require(BattlePoses.StepUntil(s, f => f.State == BattleState.Input), "input");
                    Require(!BattlePoses.Flow(s).AcceptsInput, "watch input");
                    BattlePoses.Step(s, 40);
                    break;
                case "battle-resize":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 40);
                    BattlePoses.Resize(s, 0);
                    break;
                case "battle-turn":
                    Require(BattlePoses.StepUntil(s, f => f.State == BattleState.Turn), "turn");
                    BattlePoses.Step(s, 4);
                    break;
                case "battle-turnshift":
                    Require(BattlePoses.StepUntil(s, f => f.State == BattleState.Turn), "turn");
                    BattlePoses.Step(s, 28);
                    break;
                case "battle-swap":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    Require(BattlePoses.PlayerMove(s), "move");
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-clear":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    Require(BattlePoses.PlayerMove(s), "move");
                    Require(BattlePoses.StepUntil(s, f => f.State == BattleState.Clear), "clear");
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-fall":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    Require(BattlePoses.PlayerMove(s), "move");
                    Require(BattlePoses.StepUntil(s, f => f.State == BattleState.Drop), "drop");
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-mobturn":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    Require(BattlePoses.PlayerMove(s), "move");
                    Require(BattlePoses.StepUntil(s, f => f.Side == 1 && f.Pause == 10), "mob glide");
                    BattlePoses.Step(s, 0);
                    break;
                case "battle-number":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Damage(s, 0, 35);
                    BattlePoses.Step(s, 8);
                    break;
                case "battle-win":
                case "battle-lose":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.End(s, parts[0] == "battle-win");
                    BattlePoses.Step(s, 10);
                    break;
                case "battle-surrender":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    Require(BattlePoses.Surrender(s, arg) != null, "surrender");
                    break;
                case "battle-skills":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Skills(s, 60);
                    break;
                case "battle-cast":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    Require(BattlePoses.Cast(s, 60), "cast");
                    Require(BattlePoses.StepUntil(s, f => f.State == BattleState.Skill), "skill");
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-bag":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Bag(s, BattleBagHp);
                    if (arg > 0) ClickBagSlot(arg);
                    break;
                case "battle-bag-use":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Bag(s, BattleBagHp);
                    ClickBagSlot(0);
                    BattlePoses.Step(s, 12);
                    break;
                case "battle-hpbonus":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.HpBonus(s, arg);
                    break;
                case "battle-power-full":
                case "battle-mana-full":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.FullBars(s, parts[0] == "battle-power-full", true);
                    BattlePoses.Step(s, 4);
                    BattlePoses.BlinkTo(s, parts[0] == "battle-power-full" && arg == 1);
                    break;
                case "battle-mana-cue": // battle-mana-cue:N: mana lên 2 cọc rồi N tick (thanh mana chớp rồi nháy)
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.ManaCue(s, arg);
                    break;
                case "battle-settings":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Settings(s);
                    break;
                case "battle-settings-sound":
                case "battle-settings-mute":
                    // Màn ngang chia tab: mở tab Âm thanh (màn dọc hiện hết, không có tab). "-mute": bấm "Bật âm thanh" cho tắt để thấy
                    // hai ô dưới mờ; chụp xong trả lại cài đặt âm thanh như trước.
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    bool soundBefore = HudPrefs.SoundOn;
                    HudPrefs.SoundOn = true;
                    AfterShot.Add(() => HudPrefs.SoundOn = soundBefore);
                    BattlePoses.Settings(s);
                    if (FindDeep(s.Root, BattleUiSpec.Settings.TabSound + " Tap") != null) ClickDeep(s.Root, BattleUiSpec.Settings.TabSound + " Tap");
                    if (parts[0] == "battle-settings-mute") ClickDeep(s.Root, "Check Sound");
                    break;
                case "battle-chat":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Chat(s);
                    break;
                case "battle-attack":
                case "battle-mobattack":
                case "battle-miss":
                case "battle-slash":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Attack(s, parts[0] == "battle-attack" || parts[0] == "battle-slash" ? 0 : 1,
                        parts[0] == "battle-miss" ? BattleFighterSpec.Flags.Miss : parts[0] == "battle-slash" ? BattleFighterSpec.Flags.Slash : 0);
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-sword":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    Require(BattlePoses.KindMove(s, Games.Core.Match3.Piece.Sword), "sword");
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-fill":
                case "battle-rage":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Charge(s, parts[0] == "battle-rage" ? 0 : BattlePeachRoom);
                    Require(BattlePoses.KindMove(s, parts[0] == "battle-rage" ? Games.Core.Match3.Piece.Sword : Games.Core.Match3.Piece.Peach), parts[0]);
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-gem":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Wound(s, BattleBagHp);
                    Require(BattlePoses.KindMove(s, (short)arg), "gem " + arg);
                    BattlePoses.Step(s, parts.Length > 2 && int.TryParse(parts[2], out int gt) ? gt : 0);
                    break;
                case "battle-rage-attack":
                case "battle-pvp-attack":
                case "battle-wing-attack":
                case "battle-wing-hurt":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Attack(s, parts[0] == "battle-wing-hurt" ? 1 : 0, 0, parts[0] == "battle-rage-attack");
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-wing-cast":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    SkillPoses.Cast(s, 1000, 0);
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-revive":
                case "battle-revive-me":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Revive(s, parts[0] == "battle-revive" ? 1 : 0);
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-dead":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Die(s, 1);
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-pvp":
                case "battle-pvp-costume": // đối thủ mặc cải trang 799
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30 + arg);
                    break;
                case "battle-wfx":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 40);
                    break;
                default:
                    return false;
            }
            return true;
        }

        const int BattleWfxWeapon = 83100, BattleBagHp = 40, BattleWing = 130000;

        static void ClickBagSlot(int index)
        {
            GameObject dialog = GameObject.Find("Bag Dialog") ?? throw new InvalidOperationException("Không thấy hộp Túi đồ");
            Transform pane = dialog.transform.Find("Pane/Content") ?? dialog.transform.Find("Pane");
            int seen = 0;
            foreach (Transform child in pane)
            {
                if (!child.name.StartsWith("Slot ")) continue;
                if (seen++ == index)
                {
                    Click(child.GetComponent<UnityEngine.UI.Button>());
                    return;
                }
            }
            throw new InvalidOperationException("Không thấy ô " + index);
        }

        static void Require(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException("Trận không tới bước " + what);
        }
    }
}
