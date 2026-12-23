using System.Collections.Generic;
using System.Linq;
using Games.Core.Clan;
using Games.Core.Net;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    /// <summary>
    /// Lịch sử kênh Sứ quân (ClanChat, game-server/docs/rules/clan.md#lịch-sử-chat) áp vào HUD mỗi gói một lần: màn bản đồ hiện lại sau
    /// trận gắn lại <see cref="RemoteClan"/> mà không thay chat mới bằng lịch sử cũ; HUD mới (<see cref="WorldHud.NewState"/>) thì áp lại.
    /// </summary>
    public class ClanChatHistoryOnceTests
    {
        static List<string> ClanLines(WorldHud hud) =>
            hud.State.Chat.Lines.Where(l => l.Channel == ChatState.ChatClan).Select(l => l.Text).ToList();

        static Frame History(params string[] texts)
        {
            var h = new ClanChatHistory { Replace = true };
            ulong at = 1;
            foreach (string t in texts) h.Lines.Add(new ClanChatLine { AtMs = at++, SenderId = 5, Name = "Người A", Text = t });
            return new Frame(Opcodes.S2C.ClanChat, ClanInfoMessages.WriteChat(h));
        }

        [Test]
        public void History_is_applied_once_and_new_clan_chat_survives_coming_back_from_a_battle()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var world = new WorldScreen();
                world.Create(null, host.transform);
                var router = new PacketRouter();
                var clan = new RemoteClan(router, (op, payload) => true);
                world.AttachClan(clan);
                router.Dispatch(History("cũ"));
                CollectionAssert.AreEqual(new[] { "cũ" }, ClanLines(world.Hud));

                // Dòng kênh Sứ quân nhận sau gói lịch sử.
                world.Hud.State.Chat.Lines.Add(new ChatState.ChatLine { Channel = ChatState.ChatClan, Name = "Người B", Text = "mới" });
                // Hết trận: màn hiện lại gắn lại sứ quân và dựng lại bản đồ (Open gọi ApplyClanHistory).
                world.AttachClan(null);
                world.AttachClan(clan);
                world.ApplyClanHistory();
                CollectionAssert.AreEqual(new[] { "cũ", "mới" }, ClanLines(world.Hud), "lịch sử cũ không áp lại, chat mới còn");

                // HUD mới (Open sau NewState): lịch sử đang có áp vào HUD mới.
                world.Hud.NewState();
                world.ForgetClanHistory();
                world.ApplyClanHistory();
                CollectionAssert.AreEqual(new[] { "cũ" }, ClanLines(world.Hud));

                // Gói lịch sử mới thì áp ngay.
                router.Dispatch(History("cũ", "lại"));
                CollectionAssert.AreEqual(new[] { "cũ", "lại" }, ClanLines(world.Hud));
                world.AttachClan(null);
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
