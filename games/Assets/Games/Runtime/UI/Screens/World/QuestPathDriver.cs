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
        /// <summary>Những gì tìm đường đọc ở tick này (bản đồ, quái, cổng, cấp, đồ thị, bước nhiệm vụ, cảnh, hộp chờ, modal).</summary>
        public Func<QuestPathInput> Snapshot = () => new QuestPathInput();
        public Func<Vector2, bool> OnQuestPanel = _ => false;
        public Action<string> Toast = _ => { };
        public Action<MapPlace> Talk = _ => { };
        public Action<PathMob, bool> SelectMob = (_, _) => { };
        public Action PressGate = () => { };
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
            QuestPathError error = Path.Start(Snapshot() ?? new QuestPathInput());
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
            if (GameInput.Move != Vector2.zero || GameInput.Pressed(GameAction.Jump) || GameInput.Pressed(GameAction.Attack) || GameInput.EnterPressed) return true;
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
            if (!Path.Active || Body() == null) return;
            QuestPathTick t = Path.Tick(Snapshot() ?? new QuestPathInput());
            switch (t.Outcome)
            {
                case QuestPath.Outcome.Idle:
                    break;
                case QuestPath.Outcome.Walking:
                    Keys?.Stick(t.Mask);
                    break;
                case QuestPath.Outcome.ArrivedNpc:
                    // sqa.a(sqir, sqlp, sqc) 0x1a5a9a4: nhả phím, chọn NPC (sqlp.a(Object)), nói chuyện (sqir.R()), sqcf.b().
                    Release();
                    Talk(t.Npc);
                    Label(false);
                    break;
                case QuestPath.Outcome.ArrivedMob:
                    // Nhả phím, chọn quái, quay mặt (sqlp.g(4/8)), sqa.e().
                    Release();
                    SelectMob(t.Mob, t.FaceRight);
                    Label(false);
                    break;
                case QuestPath.Outcome.EnterGate:
                    // Nhả phím, s = 1, sqir.g() 0xf089a8: lệnh 101 như nút "Vào" của HUD.
                    Keys?.Stick(0);
                    PressGate();
                    break;
                default:
                    Stop(QuestPathErrorText.Of(t.Error) ?? "");
                    break;
            }
        }

        /// <summary>
        /// Có bản đồ mới (<c>sqa.h()</c> 0x1a37aa4): đang qua cổng do mình bấm hay hộp chờ cổng đang mở thì chờ cảnh mới; không thì dừng
        /// im. <paramref name="oldScene"/> là cảnh trước khi mở bản đồ mới.
        /// </summary>
        public void MapLoaded(bool gateWaiting, int oldScene)
        {
            if (!Path.Active) return;
            Path.MapLoaded(gateWaiting, oldScene);
            if (!Path.Active) Stop("");
        }

        /// <summary><c>sqir.z()</c> → <c>sqa.i()</c>: cổng bị từ chối hay hết giờ mà đang bấm "Vào" thì dừng im.</summary>
        public void GateRefused()
        {
            if (Path.GateRefused()) Stop("");
        }

        /// <summary>Vào trận (<c>sqa.reset()</c> 0x1a364d0 rồi tick kế <c>sqcf.b()</c>, <c>j()</c>): bỏ đường, không nhắn, không đi tiếp sau trận.</summary>
        public void BattleStarted()
        {
            if (Path.Active) Stop("");
        }
    }
}
