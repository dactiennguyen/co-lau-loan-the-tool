using System;
using System.Collections.Generic;
using Games.Controls;
using Games.Core.Map;
using Games.Core.Quest;
using UnityEngine;

namespace Games.UI.Screens
{
    // docs/app/quest-pathfind.md
    /// <summary>
    /// Nối <see cref="QuestPath"/> vào màn bản đồ: chạm bảng nhiệm vụ (<c>com.g.t.sqeb.j()</c>), mỗi khung xét người chơi có
    /// chạm/bấm không (<c>com.mh.b.sqd</c>), mỗi tick bấm phím ảo qua <see cref="KeyFeed"/> như cần ảo của người chơi.
    /// </summary>
    internal sealed class QuestPathDriver
    {
        public readonly QuestPath Path = new QuestPath();

        public KeyFeed Keys;
        public Func<PlatformBody> Body = () => null;
        public Func<IReadOnlyList<MapPlace>> Places = () => null;
        public Func<HudState> State = () => null;
        public Func<bool> Modal = () => false;
        public Func<bool> Paused = () => false;
        public Func<Vector2, bool> OnQuestPanel = _ => false;
        public Action<string> Toast = _ => { };
        public Action<MapPlace> Talk = _ => { };
        public Action<bool> Label = _ => { };

        /// <summary><c>com.g.t.sqeb.j()</c> 0x387464c: đang tìm đường thì <c>sqa.e()</c>; không thì <c>sqa.a(sqea.b(sqin.r))</c> và
        /// toast lời nhắn nếu có (<c>com.g.o.sqr.a</c>), rồi <c>k()</c> đổi chữ.</summary>
        public void Toggle()
        {
            if (Path.Active)
            {
                Stop(null);
                return;
            }
            HudState s = State();
            QuestState.QuestStep st = s?.Quest.CurrentStep;
            QuestPathError error = Path.Start(st?.Kind ?? 0, st?.Target ?? -1, s?.Quest.Id ?? -1, s?.Quest.StepIndex ?? -1);
            if (error != QuestPathError.None) Toast(QuestPathErrorText.Of(error));
            Label(Path.Active);
        }

        /// <summary><c>sqa.a(String)</c> 0x1a33100 / <c>sqa.g()</c>: nhả phím ảo, <c>sqcf.b()</c>, quên đường, toast nếu có lời.</summary>
        public void Stop(string message)
        {
            bool was = Path.Active;
            Path.Stop();
            Release();
            if (!string.IsNullOrWhiteSpace(message)) Toast(message);
            if (was || message != null) Label(false);
        }

        void Release()
        {
            Keys?.Stick(0);
            Body()?.DropKeys();
        }

        /// <summary>
        /// Đầu khung (pha Input). <c>com.mh.b.sqd</c>: phím bất kỳ (<c>keyDown</c> 0x1a6993c) hay chạm mà vật dưới ngón tay không
        /// thuộc bảng nhiệm vụ (<c>touchDown</c> 0x1a66930) lúc đang tìm đường thì <c>sqa.g()</c>. Trả true khi vẫn đang tìm đường
        /// (màn bỏ qua cần ảo của người chơi trong khung này).
        /// </summary>
        public bool Frame()
        {
            if (!Path.Active) return false;
            if (PlayerActed()) Stop(null);
            return Path.Active;
        }

        bool PlayerActed()
        {
            if (GameInput.Move != Vector2.zero || GameInput.Pressed(GameAction.Jump) || GameInput.Pressed(GameAction.Attack)) return true;
            if (!Application.isPlaying) return false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && !OnQuestPanel(t.position)) return true;
            }
            bool mouse = false;
            for (int b = 0; b < 3; b++)
            {
                if (!Input.GetMouseButtonDown(b)) continue;
                mouse = true;
                if (!OnQuestPanel(Input.mousePosition)) return true;
            }
            return Input.anyKeyDown && !mouse && Input.touchCount == 0;
        }

        /// <summary>Một tick logic, trước khi nhân vật bước (<c>sqa.a(sqir)</c> 0x1a393fc).</summary>
        public void Tick()
        {
            PlatformBody body = Body();
            if (!Path.Active || body == null) return;
            // com.g.e.sqex.a(Stage): có cửa sổ modal đang hiện thì sqa.e().
            if (Modal())
            {
                Stop(null);
                return;
            }
            if (Paused()) return;
            HudState s = State();
            QuestPath.Outcome o = Path.Tick(body, Keys, Places(), s?.Quest.Id ?? -1, s?.Quest.StepIndex ?? -1, out int mask, out MapPlace npc, out QuestPathError error);
            switch (o)
            {
                case QuestPath.Outcome.Walking:
                    Keys.Stick(mask);
                    break;
                case QuestPath.Outcome.Arrived:
                    // sqa.a(sqir, sqlp, sqc) 0x1a5a9a4: nhả phím, chọn NPC (sqlp.a(Object)), nói chuyện (sqir.R()), sqcf.b().
                    Release();
                    Talk(npc);
                    Label(false);
                    break;
                default:
                    Stop(QuestPathErrorText.Of(error) ?? "");
                    break;
            }
        }
    }
}
