# Giai đoạn D: bảng dời file của Core (D1, D2)

## Giai đoạn D1: dời file

Bước D1 của [unity-refactor.md](unity-refactor.md#d-chia-core-theo-nghiệp-vụ): chỉ dời file (`git mv` cả `.cs` lẫn `.cs.meta`, giữ GUID) và đổi namespace theo thư mục mới, không đổi logic (`ilcmp.sh --ignore-namespace 3495a9e5`: 0 khác biệt). Đường dẫn tính từ `games/Assets/Games/Core/`. Các file không có trong bảng (`Ai/`, `Art/`, `Auth/`, `Controls/`, `Items/`, `Match3/`, `Skills/` cũ và phần mạng chung của `Net/`) giữ nguyên chỗ.

| Cũ | Mới | Namespace mới |
|---|---|---|
| `Specs/AutoAiSpec.cs` | `Ai/AutoAiSpec.cs` | `Games.Core.Ai` |
| `Specs/DecorSpec.cs` | `Art/DecorSpec.cs` | `Games.Core.Art` |
| `Specs/FxSpec.cs` | `Art/FxSpec.cs` | `Games.Core.Art` |
| `Specs/LabelSpec.cs` | `Art/LabelSpec.cs` | `Games.Core.Art` |
| `Specs/LookSpec.cs` | `Art/LookSpec.cs` | `Games.Core.Art` |
| `Specs/MotionSpec.cs` | `Art/MotionSpec.cs` | `Games.Core.Art` |
| `Specs/RecolorSpec.cs` | `Art/RecolorSpec.cs` | `Games.Core.Art` |
| `Specs/SlotFxSpec.cs` | `Art/SlotFxSpec.cs` | `Games.Core.Art` |
| `Specs/SpriteSpec.cs` | `Art/SpriteSpec.cs` | `Games.Core.Art` |
| `Specs/WaitSpinnerSpec.cs` | `Art/WaitSpinnerSpec.cs` | `Games.Core.Art` |
| `Specs/WeaponFxSpec.cs` | `Art/WeaponFxSpec.cs` | `Games.Core.Art` |
| `Specs/AccountSpec.cs` | `Auth/AccountSpec.cs` | `Games.Core.Auth` |
| `Specs/AttributeSpec.cs` | `Auth/AttributeSpec.cs` | `Games.Core.Auth` |
| `Net/AuthMessages.cs` | `Auth/AuthMessages.cs` | `Games.Core.Auth` |
| `Specs/AuthSpec.cs` | `Auth/AuthSpec.cs` | `Games.Core.Auth` |
| `Specs/CharacterOptionSpec.cs` | `Auth/CharacterOptionSpec.cs` | `Games.Core.Auth` |
| `Battle/AutoClock.cs` | `AutoFarm/AutoClock.cs` | `Games.Core.AutoFarm` |
| `Battle/AutoFarmController.cs` | `AutoFarm/AutoFarmController.cs` | `Games.Core.AutoFarm` |
| `Specs/AutoFarmSpec.cs` | `AutoFarm/AutoFarmSpec.cs` | `Games.Core.AutoFarm` |
| `Net/AutoMessages.cs` | `AutoFarm/AutoMessages.cs` | `Games.Core.AutoFarm` |
| `Battle/AutoPieces.cs` | `AutoFarm/AutoPieces.cs` | `Games.Core.AutoFarm` |
| `Battle/AutoPlay.cs` | `AutoFarm/AutoPlay.cs` | `Games.Core.AutoFarm` |
| `World/AutoSeek.cs` | `AutoFarm/AutoSeek.cs` | `Games.Core.AutoFarm` |
| `Battle/AutoSettings.cs` | `AutoFarm/AutoSettings.cs` | `Games.Core.AutoFarm` |
| `Battle/IAutoTransport.cs` | `AutoFarm/IAutoTransport.cs` | `Games.Core.AutoFarm` |
| `Net/RemoteAuto.cs` | `AutoFarm/RemoteAuto.cs` | `Games.Core.AutoFarm` |
| `Net/BattleMessages.cs` | `Battle/Net/BattleMessages.cs` | `Games.Core.Battle.Net` |
| `Net/RemoteBattle.cs` | `Battle/Net/RemoteBattle.cs` | `Games.Core.Battle.Net` |
| `Specs/RemoteBattleSpec.cs` | `Battle/Net/RemoteBattleSpec.cs` | `Games.Core.Battle.Net` |
| `Battle/BarHold.cs` | `Battle/Presentation/BarHold.cs` | `Games.Core.Battle.Presentation` |
| `Specs/BattleBoardSpec.cs` | `Battle/Presentation/BattleBoardSpec.cs` | `Games.Core.Battle.Presentation` |
| `Specs/BattleFighterSpec.cs` | `Battle/Presentation/BattleFighterSpec.cs` | `Games.Core.Battle.Presentation` |
| `Battle/BattleFx.cs` | `Battle/Presentation/BattleFx.cs` | `Games.Core.Battle.Presentation` |
| `Specs/BattleFxSpec.cs` | `Battle/Presentation/BattleFxSpec.cs` | `Games.Core.Battle.Presentation` |
| `Battle/BattleGeometry.cs` | `Battle/Presentation/BattleGeometry.cs` | `Games.Core.Battle.Presentation` |
| `Specs/BattleLayoutSpec.cs` | `Battle/Presentation/BattleLayoutSpec.cs` | `Games.Core.Battle.Presentation` |
| `Battle/BattlePet.cs` | `Battle/Presentation/BattlePet.cs` | `Games.Core.Battle.Presentation` |
| `Battle/BlowBar.cs` | `Battle/Presentation/BlowBar.cs` | `Games.Core.Battle.Presentation` |
| `Battle/BoardFx.cs` | `Battle/Presentation/BoardFx.cs` | `Games.Core.Battle.Presentation` |
| `Battle/BuffRow.cs` | `Battle/Presentation/BuffRow.cs` | `Games.Core.Battle.Presentation` |
| `Battle/CritVibration.cs` | `Battle/Presentation/CritVibration.cs` | `Games.Core.Battle.Presentation` |
| `Battle/FighterMotion.cs` | `Battle/Presentation/FighterMotion.cs` | `Games.Core.Battle.Presentation` |
| `Battle/GemFlight.cs` | `Battle/Presentation/GemFlight.cs` | `Games.Core.Battle.Presentation` |
| `Battle/HitCount.cs` | `Battle/Presentation/HitCount.cs` | `Games.Core.Battle.Presentation` |
| `Battle/HitSpark.cs` | `Battle/Presentation/HitSpark.cs` | `Games.Core.Battle.Presentation` |
| `Battle/OrbSwarm.cs` | `Battle/Presentation/OrbSwarm.cs` | `Games.Core.Battle.Presentation` |
| `Battle/PieceMotion.cs` | `Battle/Presentation/PieceMotion.cs` | `Games.Core.Battle.Presentation` |
| `Battle/PowerBlink.cs` | `Battle/Presentation/PowerBlink.cs` | `Games.Core.Battle.Presentation` |
| `Battle/ScreenShake.cs` | `Battle/Presentation/ScreenShake.cs` | `Games.Core.Battle.Presentation` |
| `Battle/ShockBolt.cs` | `Battle/Presentation/ShockBolt.cs` | `Games.Core.Battle.Presentation` |
| `Battle/SkillChain.cs` | `Battle/Presentation/SkillChain.cs` | `Games.Core.Battle.Presentation` |
| `Specs/SkillFxSpec.cs` | `Battle/Presentation/SkillFxSpec.cs` | `Games.Core.Battle.Presentation` |
| `Battle/SkillScript.cs` | `Battle/Presentation/SkillScript.cs` | `Games.Core.Battle.Presentation` |
| `Specs/SkillScriptSpec.cs` | `Battle/Presentation/SkillScriptSpec.cs` | `Games.Core.Battle.Presentation` |
| `Battle/SoundMixer.cs` | `Battle/Presentation/SoundMixer.cs` | `Games.Core.Battle.Presentation` |
| `Specs/SoundSpec.cs` | `Battle/Presentation/SoundSpec.cs` | `Games.Core.Battle.Presentation` |
| `Battle/StepPacer.cs` | `Battle/Presentation/StepPacer.cs` | `Games.Core.Battle.Presentation` |
| `Battle/BattleFlow.cs` | `Battle/Rules/BattleFlow.cs` | `Games.Core.Battle.Rules` |
| `Specs/BattleFlowSpec.cs` | `Battle/Rules/BattleFlowSpec.cs` | `Games.Core.Battle.Rules` |
| `Battle/BattleModels.cs` | `Battle/Rules/BattleModels.cs` | `Games.Core.Battle.Rules` |
| `Battle/BattleResult.cs` | `Battle/Rules/BattleResult.cs` | `Games.Core.Battle.Rules` |
| `Specs/BattleResultSpec.cs` | `Battle/Rules/BattleResultSpec.cs` | `Games.Core.Battle.Rules` |
| `Specs/SkillBoardSpec.cs` | `Battle/Rules/SkillBoardSpec.cs` | `Games.Core.Battle.Rules` |
| `Net/CharacterMessages.cs` | `Character/CharacterMessages.cs` | `Games.Core.Character` |
| `Net/RemoteCharacter.cs` | `Character/RemoteCharacter.cs` | `Games.Core.Character` |
| `World/ChatBubble.cs` | `Chat/ChatBubble.cs` | `Games.Core.Chat` |
| `Specs/ChatBubbleSpec.cs` | `Chat/ChatBubbleSpec.cs` | `Games.Core.Chat` |
| `World/GameText.cs` | `Common/GameText.cs` | `Games.Core.Common` |
| `Specs/GameTextSpec.cs` | `Common/GameTextSpec.cs` | `Games.Core.Common` |
| `Specs/Palette.cs` | `Common/Palette.cs` | `Games.Core.Common` |
| `World/StickSectors.cs` | `Controls/StickSectors.cs` | `Games.Core.Controls` |
| `Specs/StickSpec.cs` | `Controls/StickSpec.cs` | `Games.Core.Controls` |
| `World/CraftBench.cs` | `Craft/CraftBench.cs` | `Games.Core.Craft` |
| `World/CraftMenu.cs` | `Craft/CraftMenu.cs` | `Games.Core.Craft` |
| `Net/CraftMessages.cs` | `Craft/CraftMessages.cs` | `Games.Core.Craft` |
| `Specs/CraftSpec.cs` | `Craft/CraftSpec.cs` | `Games.Core.Craft` |
| `Net/RemoteCraft.cs` | `Craft/RemoteCraft.cs` | `Games.Core.Craft` |
| `Net/DailyMessages.cs` | `Daily/DailyMessages.cs` | `Games.Core.Daily` |
| `Net/FriendMessages.cs` | `Friends/FriendMessages.cs` | `Games.Core.Friends` |
| `Net/RemoteFriends.cs` | `Friends/RemoteFriends.cs` | `Games.Core.Friends` |
| `World/GiftCodeBox.cs` | `GiftCode/GiftCodeBox.cs` | `Games.Core.GiftCode` |
| `Specs/GiftCodeSpec.cs` | `GiftCode/GiftCodeSpec.cs` | `Games.Core.GiftCode` |
| `Net/GiftMessages.cs` | `GiftCode/GiftMessages.cs` | `Games.Core.GiftCode` |
| `Specs/ItemActionSpec.cs` | `Items/ItemActionSpec.cs` | `Games.Core.Items` |
| `Specs/ItemSpec.cs` | `Items/ItemSpec.cs` | `Games.Core.Items` |
| `World/LuckyBoard.cs` | `Lucky/LuckyBoard.cs` | `Games.Core.Lucky` |
| `Net/LuckyMessages.cs` | `Lucky/LuckyMessages.cs` | `Games.Core.Lucky` |
| `Net/RemoteLuckyFlip.cs` | `Lucky/RemoteLuckyFlip.cs` | `Games.Core.Lucky` |
| `World/MailMarketText.cs` | `Mail/MailMarketText.cs` | `Games.Core.Mail` |
| `Net/MailMessages.cs` | `Mail/MailMessages.cs` | `Games.Core.Mail` |
| `Net/RemoteMail.cs` | `Mail/RemoteMail.cs` | `Games.Core.Mail` |
| `Specs/AttackSpec.cs` | `Map/AttackSpec.cs` | `Games.Core.Map` |
| `World/DayNight.cs` | `Map/DayNight.cs` | `Games.Core.Map` |
| `Specs/DayNightSpec.cs` | `Map/DayNightSpec.cs` | `Games.Core.Map` |
| `Specs/DropSpec.cs` | `Map/DropSpec.cs` | `Games.Core.Map` |
| `World/FrameTicks.cs` | `Map/FrameTicks.cs` | `Games.Core.Map` |
| `World/GroundDrop.cs` | `Map/GroundDrop.cs` | `Games.Core.Map` |
| `Net/GroundMessages.cs` | `Map/GroundMessages.cs` | `Games.Core.Map` |
| `World/KeyFeed.cs` | `Map/KeyFeed.cs` | `Games.Core.Map` |
| `Specs/LadderSpec.cs` | `Map/LadderSpec.cs` | `Games.Core.Map` |
| `World/MapAttack.cs` | `Map/MapAttack.cs` | `Games.Core.Map` |
| `World/MapData.cs` | `Map/MapData.cs` | `Games.Core.Map` |
| `World/MapEntities.cs` | `Map/MapEntities.cs` | `Games.Core.Map` |
| `Specs/MapEntitySpec.cs` | `Map/MapEntitySpec.cs` | `Games.Core.Map` |
| `World/MapSpawn.cs` | `Map/MapSpawn.cs` | `Games.Core.Map` |
| `Specs/MapSpec.cs` | `Map/MapSpec.cs` | `Games.Core.Map` |
| `World/MapTicks.cs` | `Map/MapTicks.cs` | `Games.Core.Map` |
| `Specs/MobSpec.cs` | `Map/MobSpec.cs` | `Games.Core.Map` |
| `World/MoveState.cs` | `Map/MoveState.cs` | `Games.Core.Map` |
| `Specs/NpcDialogSpec.cs` | `Map/NpcDialogSpec.cs` | `Games.Core.Map` |
| `World/PathPlanner.cs` | `Map/PathPlanner.cs` | `Games.Core.Map` |
| `Specs/PhysicsSpec.cs` | `Map/PhysicsSpec.cs` | `Games.Core.Map` |
| `World/PlatformBody.Attack.cs` | `Map/PlatformBody.Attack.cs` | `Games.Core.Map` |
| `World/PlatformBody.Clone.cs` | `Map/PlatformBody.Clone.cs` | `Games.Core.Map` |
| `World/PlatformBody.Fly.cs` | `Map/PlatformBody.Fly.cs` | `Games.Core.Map` |
| `World/PlatformBody.Keys.cs` | `Map/PlatformBody.Keys.cs` | `Games.Core.Map` |
| `World/PlatformBody.Ladder.cs` | `Map/PlatformBody.Ladder.cs` | `Games.Core.Map` |
| `World/PlatformBody.Sound.cs` | `Map/PlatformBody.Sound.cs` | `Games.Core.Map` |
| `World/PlatformBody.Walk.cs` | `Map/PlatformBody.Walk.cs` | `Games.Core.Map` |
| `World/PlatformBody.Walls.cs` | `Map/PlatformBody.Walls.cs` | `Games.Core.Map` |
| `World/PlatformBody.cs` | `Map/PlatformBody.cs` | `Games.Core.Map` |
| `Net/RemoteWorld.cs` | `Map/RemoteWorld.cs` | `Games.Core.Map` |
| `World/ReturnPose.cs` | `Map/ReturnPose.cs` | `Games.Core.Map` |
| `World/ServerGround.cs` | `Map/ServerGround.cs` | `Games.Core.Map` |
| `Specs/SpawnSpec.cs` | `Map/SpawnSpec.cs` | `Games.Core.Map` |
| `Specs/TileSpec.cs` | `Map/TileSpec.cs` | `Games.Core.Map` |
| `Net/WorldMessages.cs` | `Map/WorldMessages.cs` | `Games.Core.Map` |
| `Net/MarketMessages.cs` | `Market/MarketMessages.cs` | `Games.Core.Market` |
| `Net/RemoteMarket.cs` | `Market/RemoteMarket.cs` | `Games.Core.Market` |
| `Specs/Match3Spec.cs` | `Match3/Match3Spec.cs` | `Games.Core.Match3` |
| `Net/OpenMessages.cs` | `Open/OpenMessages.cs` | `Games.Core.Open` |
| `Net/RemoteOpen.cs` | `Open/RemoteOpen.cs` | `Games.Core.Open` |
| `World/Pet.cs` | `Pet/Pet.cs` | `Games.Core.Pet` |
| `World/PetAnimator.cs` | `Pet/PetAnimator.cs` | `Games.Core.Pet` |
| `World/PetFollow.cs` | `Pet/PetFollow.cs` | `Games.Core.Pet` |
| `World/PetGround.cs` | `Pet/PetGround.cs` | `Games.Core.Pet` |
| `World/PetPlacement.cs` | `Pet/PetPlacement.cs` | `Games.Core.Pet` |
| `World/PetRandom.cs` | `Pet/PetRandom.cs` | `Games.Core.Pet` |
| `World/PetSmoothing.cs` | `Pet/PetSmoothing.cs` | `Games.Core.Pet` |
| `World/MapPlayer.cs` | `Players/MapPlayer.cs` | `Games.Core.Players` |
| `Net/PlayerMessages.cs` | `Players/PlayerMessages.cs` | `Games.Core.Players` |
| `World/PlayerRoster.cs` | `Players/PlayerRoster.cs` | `Games.Core.Players` |
| `World/PlayerTrack.cs` | `Players/PlayerTrack.cs` | `Games.Core.Players` |
| `Net/RemotePlayers.cs` | `Players/RemotePlayers.cs` | `Games.Core.Players` |
| `Net/ZoneMessages.cs` | `Players/ZoneMessages.cs` | `Games.Core.Players` |
| `World/PrivilegeRules.cs` | `Privilege/PrivilegeRules.cs` | `Games.Core.Privilege` |
| `Specs/PrivilegeSpec.cs` | `Privilege/PrivilegeSpec.cs` | `Games.Core.Privilege` |
| `Net/Panels.cs` | `Quest/Panels.cs` | `Games.Core.Quest` |
| `World/QuestArrow.cs` | `Quest/QuestArrow.cs` | `Games.Core.Quest` |
| `Specs/QuestArrowSpec.cs` | `Quest/QuestArrowSpec.cs` | `Games.Core.Quest` |
| `World/QuestPath.cs` | `Quest/QuestPath.cs` | `Games.Core.Quest` |
| `Specs/QuestPathSpec.cs` | `Quest/QuestPathSpec.cs` | `Games.Core.Quest` |
| `Net/RemoteShop.cs` | `Shop/RemoteShop.cs` | `Games.Core.Shop` |
| `Net/ShopMessages.cs` | `Shop/ShopMessages.cs` | `Games.Core.Shop` |
| `World/ShopRules.cs` | `Shop/ShopRules.cs` | `Games.Core.Shop` |
| `Specs/ShopSpec.cs` | `Shop/ShopSpec.cs` | `Games.Core.Shop` |
| `Specs/BattleSkillSpec.cs` | `Skills/BattleSkillSpec.cs` | `Games.Core.Skills` |
| `Specs/SkillTreeSpec.cs` | `Skills/SkillTreeSpec.cs` | `Games.Core.Skills` |
| `Net/RemoteSmith.cs` | `Smith/RemoteSmith.cs` | `Games.Core.Smith` |
| `World/SmithBench.cs` | `Smith/SmithBench.cs` | `Games.Core.Smith` |
| `World/SmithMenu.cs` | `Smith/SmithMenu.cs` | `Games.Core.Smith` |
| `Net/SmithMessages.cs` | `Smith/SmithMessages.cs` | `Games.Core.Smith` |
| `Specs/SmithSpec.cs` | `Smith/SmithSpec.cs` | `Games.Core.Smith` |
| `Net/RemoteWelfare.cs` | `Welfare/RemoteWelfare.cs` | `Games.Core.Welfare` |
| `World/WelfareBox.cs` | `Welfare/WelfareBox.cs` | `Games.Core.Welfare` |
| `Net/WelfareMessages.cs` | `Welfare/WelfareMessages.cs` | `Games.Core.Welfare` |

## Giai đoạn D2: cắt vòng phụ thuộc

Bước D2: dời kiểu và thành viên để mỗi thư mục chỉ dùng thư mục "thấp" hơn, không đổi logic (`ilcmp.sh --ignore-namespace bab0371e`: khác biệt chỉ ở chỗ thân hàm dời sang kiểu khác, lời gọi trỏ chỗ mới, và `IBattleAdvisor`). Đường dẫn tính từ `games/Assets/Games/Core/`.

### File dời (`git mv`, giữ GUID)

| Cũ | Mới | Namespace mới | Vì sao |
|---|---|---|---|
| `AutoFarm/AutoPlay.cs` | `Battle/Rules/AutoPlay.cs` | `Games.Core.Battle.Rules` | `AutoPlayConfig` (cài đặt tự chơi `sqa`) là dữ liệu của trận, `BattleFlow` giữ nó |
| `Battle/Presentation/StepPacer.cs` | `Battle/Rules/StepPacer.cs` | `Games.Core.Battle.Rules` | nhịp `sqjv` dùng trong chờ của `BattleFlow` (`CastWait`) |
| `Battle/Presentation/BattleBoardSpec.cs` | `Battle/Rules/BattleBoardSpec.cs` | `Games.Core.Battle.Rules` | số đo bàn dùng chung luật (chờ rơi: `Cell`, `FallStep`, `RefillStartRow`) và hình |
| `Battle/Presentation/BattlePet.cs` | `Pet/BattlePet.cs` | `Games.Core.Pet` | thú trong trận là phần của nghiệp vụ Thú; `Battle` không dùng `Pet` |
| `Art/CharacterMotion.cs` | `Map/CharacterMotion.cs` | `Games.Core.Map` | đếm theo tick bản đồ `PhysicsSpec.Tick`; `Art` không dùng `Map` |

### Kiểu tách ra file mới

| Kiểu | Từ | Sang |
|---|---|---|
| `IBattleAdvisor` (mới), `AutoChoice` | `Ai/AutoAi.cs` | `Battle/Rules/IBattleAdvisor.cs` |
| `AutoPlaySpec.Levels` (trước là `AutoAiSpec.Levels`), `AutoPlaySpec.DefaultPieceOrder` (trước là `AutoFarmSpec.Window.DefaultPieceOrder`) | `Ai/AutoAiSpec.cs`, `AutoFarm/AutoFarmSpec.cs` | `Battle/Rules/AutoPlaySpec.cs` |
| `SkillTargets.Anchors` (trước là `RemoteBattle.SkillTargets`), `AllInLine` | `Battle/Net/RemoteBattle.cs` | `Battle/Rules/SkillTargets.cs` |
| `Appearance`, `CharacterRecord`, `ClanTag` (+ `ClanTag.RoleNames`, trước là `LabelSpec.ClanRoleNames`) | `Auth/AuthService.cs`, `Art/CharacterLabelLayout.cs`, `Art/LabelSpec.cs` | `Common/CharacterRecord.cs` |
| `CharacterInfo`, `ItemRow`, `DurabilityRow`, `EffectRow`, `SkillRow` (model, tên giữ nguyên) | `Character/CharacterMessages.cs` | `Character/CharacterModels.cs` |
| `ItemStatLines` | `Character/CharacterMessages.cs` | `Items/ItemStatLines.cs` |
| `ItemKinds.IsStone` (trước là `SmithBench.IsStone`; `StoneFirst`, `StoneLast` từ `SmithSpec` sang `ItemSpec`) | `Smith/SmithBench.cs` | `Items/ItemKinds.cs` |
| `PathPlannerSpec` (`MaxNodes`, `SettleTicks`, `CellSize`, `HeuristicDiv`, `SearchBudgetMs`, trước ở `QuestPathSpec`) | `Quest/QuestPathSpec.cs` | `Map/PathPlannerSpec.cs` |

### Thành viên dời

| Cũ | Mới |
|---|---|
| `BattleReward.Read(won, PacketReader)` | `BattleMessages.Reward(won, PacketReader)` (`Battle/Net`) |
| `PieceMotion.DropTicks`, `SkillScript.CastWait` | `BattleFlow.DropTicks`, `BattleFlow.CastWait` |
| `SkillScriptSpec.Wait.Add`, `Phoenix`, `PhoenixFloor` | `BattleFlowSpec.Cast.Add`, `Phoenix`, `PhoenixFloor` |
| `BattleClockSpec.SecondMs` | `BattleFlowSpec.SecondMs` |
| `BattleCountSpec.SkipKind`, `MinShown`, `Floor` | `BattleFlowSpec.Count.SkipKind`, `MinShown`, `Floor` |
| `RemoteBattleSpec.TimedKind` | `BattleFlowSpec.TimedKind` |
| `MapAttack.PlayerLabel` | `MapPlayer.PlayerLabel` (`Players`) |
| `BattleFlow.Ai` (tự `new AutoAi()`) | bỏ; `BattleFlow(stage, start, advisor, …)` nhận `IBattleAdvisor`, người dựng trận (`BattleController`, test) tạo `new AutoAi()` và giữ nó để đặt `Tree`, `Meet` |

### Phụ thuộc giữa các thư mục sau D2

Tính bằng script từ dòng `using Games.Core.…` và tên đầy đủ `Games.Core.…` trong code (không tính comment):

| Thư mục | Dùng |
|---|---|
| `Ai` | Battle.Rules, Match3, Skills |
| `Art` | Common |
| `Auth` | Art, Common, Net |
| `AutoFarm` | Battle.Rules, Map, Net, Skills |
| `Battle.Net` | Battle.Presentation, Battle.Rules, Character, Map, Match3, Net, Skills |
| `Battle.Presentation` | Art, Battle.Rules, Match3, Skills |
| `Battle.Rules` | Common, Match3, Skills |
| `Character` | Auth, Items, Net |
| `Chat` | Map |
| `Common` | |
| `Controls` | |
| `Craft` | Items, Map, Net, Shop, Smith |
| `Daily` | Net |
| `Friends` | Map, Net |
| `GiftCode` | Common, Net |
| `Items` | Art, Common, Net |
| `Lucky` | Items, Net |
| `Mail` | Common, Items, Net |
| `Map` | Art, Common, Controls, Daily, Items, Net |
| `Market` | Character, Items, Net |
| `Match3` | |
| `Net` | |
| `Open` | Net |
| `Pet` | Art, Map |
| `Players` | Art, Auth, Common, Map, Net |
| `Privilege` | Common |
| `Quest` | Map |
| `Shop` | Items, Net |
| `Skills` | |
| `Smith` | Character, Craft, Items, Map, Net |
| `Welfare` | GiftCode, Lucky, Net |

Vòng còn lại: `Craft` ↔ `Smith`. Menu NPC thợ rèn ghép dòng của cả hai (`SmithMenu` dùng `CraftMenu.Root`, `SpiritRows`, `CraftSpec.MenuRoot`;
`CraftMenu` dùng `SmithSpec.Menu*`) và hai bàn dùng chữ của nhau (`CraftSpec.AlreadyPicked`, `Enough` trong `SmithBench`; `SmithSpec.NotEnough`,
`ItemChanged`, `Busy*` trong `CraftBench`). Cắt cần dựng lại menu NPC (một chỗ ghép menu ở trên cả hai), không phải dời một kiểu: để lại.
Hướng chưa đẹp nhưng không thành vòng: `Map` → `Daily` (`RemoteWorld` nhận gói DailyQuest và giữ `Daily`; tách ra `RemoteDaily` phải đổi cách
`Runtime` nối phiên), `Character/CharacterMessages.cs` trỏ `Games.Core.Quest.Panels` trong một `cref` của comment.
