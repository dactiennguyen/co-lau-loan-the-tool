using System;
using System.Collections.Generic;
using Games.Core.Battle.Rules;
using Games.Core.Skills;
using Games.Core.Trials;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using SkillDialogSpec = Games.Core.Skills.BattleSkillSpec.Dialog;

namespace Games.UI.Screens
{
    static class SkillDialog
    {
        public static GameObject Open(Transform parent, Fighter player, TrialCharge trial, SkillTree tree, Func<int, bool> use)
        {
            var learned = new List<int>();
            foreach (FighterSkill s in player.Skills) if (s.Id > 0) learned.Add(s.Id);
            Transform overlay = UiKit.Overlay(parent);
            Image block = UiKit.Image("Skill Dialog", overlay, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            UiKit.Click(block, () => UnityEngine.Object.Destroy(go));

            BattleDialogLayout.Boxed box = BattleDialogLayout.Box(SkillDialogSpec.PaneW, SkillDialogSpec.PaneH);
            BagDialog.Shell(block.transform, SkillDialogSpec.Title, box, () => UnityEngine.Object.Destroy(go));
            RectTransform view = UiKit.Node(block.transform, "Pane", box.Pane.x, box.Pane.y, SkillDialogSpec.PaneW, SkillDialogSpec.PaneH, Edge.C);
            view.gameObject.AddComponent<Image>().color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform pane = UiKit.Node("Content", view);
            pane.anchorMin = new Vector2(0, 1);
            pane.anchorMax = new Vector2(1, 1);
            pane.pivot = new Vector2(0, 1);
            pane.anchoredPosition = Vector2.zero;
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = pane;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = UiKitSpec.Scroll.Sensitivity;

            int columns = Math.Max(1, Math.Min(SkillDialogSpec.MaxColumns, learned.Count));
            float gridW = SkillDialogSpec.Pitch * columns - (SkillDialogSpec.Pitch - SkillDialogSpec.Cell);
            // gy chừa chỗ cho bốn góc nhảy ra (FocusBounce) ở hàng đầu, không thì RectMask2D cắt mất góc trên.
            float gx = (SkillDialogSpec.PaneW - gridW) / 2, gy = BattleUiSpec.Bag.FocusBounce;
            int rows = (learned.Count + columns - 1) / columns;
            pane.sizeDelta = new Vector2(0, Mathf.Max(SkillDialogSpec.PaneH, SkillDialogSpec.Pitch * rows + SkillDialogSpec.ExtraHeight) * HudStageSpec.Scale);
            float textY = gy + SkillDialogSpec.Pitch * rows + BattleSkillSpec.Open.NameGap;
            Text name = UiKit.Txt(pane, "Name", "", TextStyle.Body(SkillDialogSpec.NameFont, UiColor.Of(SkillDialogSpec.NameColor), TextAnchor.UpperLeft), 0, textY, SkillDialogSpec.PaneW, BattleSkillSpec.Open.LineH);
            Text cost = UiKit.Txt(pane, "Cost", "", TextStyle.Body(SkillDialogSpec.InfoFont, UiColor.Of(SkillDialogSpec.InfoColor), TextAnchor.UpperLeft), 0, textY + BattleSkillSpec.Open.LineH, SkillDialogSpec.PaneW, BattleSkillSpec.Open.LineH);
            float descY = textY + 2 * BattleSkillSpec.Open.LineH;
            Text desc = UiKit.Txt(pane, "Description", "", TextStyle.Body(SkillDialogSpec.DescFont, UiColor.Of(SkillDialogSpec.DescColor), TextAnchor.UpperLeft).Wrapped(), 0, descY, SkillDialogSpec.PaneW,
                Mathf.Max(BattleSkillSpec.Open.LineH, pane.sizeDelta.y / HudStageSpec.Scale - descY));
            // Chủ game chọn 11/12: ô đang chọn đánh dấu bằng bốn góc nhảy như Túi đồ (BagDialog.FocusCorners ôm sát ô 42), thay cho
            // ảnh slot-focus cả ô 47 đứng yên: docs/app/battle-skills.md#nút-và-hộp-kỹ-năng.
            BagDialog.FocusCorners focus = BagDialog.FocusCorners.Make(pane, SkillDialogSpec.Cell);
            int selected = -1;
            int Cost(int id) => TrialCharge.Cost(BattleSkillSpec.Cost(id), trial);

            void Select(int i)
            {
                selected = i;
                int id = learned[i];
                name.text = BattleSkillSpec.Name(id);
                // Giá đã bớt không chẵn thành: ghi số nội lực.
                cost.text = SkillDialogSpec.CostPrefix + (Cost(id) == BattleSkillSpec.Cost(id) ? Cost(id) / BattleSkillSpec.ManaPerStep + SkillDialogSpec.CostSuffix : Cost(id).ToString());
                desc.text = tree != null ? tree.Description(id, player.SkillLevel(id)) : "";
                focus.At(gx + i % columns * SkillDialogSpec.Pitch, gy + i / columns * SkillDialogSpec.Pitch);
            }

            for (int i = 0; i < learned.Count; i++)
            {
                int k = i, id = learned[i];
                bool grey = player.Mana < Cost(id);
                string key = SkillDialogSpec.IconPrefix + BattleSkillSpec.Element(id) + (grey ? SkillDialogSpec.GreySuffix : "");
                Image icon = UiKit.Img(pane, "Skill " + id, "", gx + i % columns * SkillDialogSpec.Pitch, gy + i / columns * SkillDialogSpec.Pitch, SkillDialogSpec.Cell, SkillDialogSpec.Cell);
                icon.sprite = BattleArt.Load() != null ? BattleArt.Load().Cell(key, SkillDialogSpec.Strip, 1, BattleSkillSpec.Index(id) % SkillDialogSpec.Strip, 0) : null;
                icon.color = icon.sprite != null ? Color.white : HudColorSpec.MissingSprite;
                UiKit.Click(icon, () => Press(selected == k, player.Mana >= Cost(id), () => Select(k), () => use?.Invoke(id), () => UnityEngine.Object.Destroy(go)));
            }
            focus.transform.SetAsLastSibling();
            if (learned.Count > 0) Select(0);
            else focus.gameObject.SetActive(false);
            SkillDialogKeys keys = go.AddComponent<SkillDialogKeys>();
            keys.Move = move =>
            {
                int next = SkillGrid.Neighbour(selected, learned.Count, move);
                if (next >= 0) Select(next);
            };
            keys.Use = () =>
            {
                if (selected < 0) return;
                int id = learned[selected];
                Press(true, player.Mana >= Cost(id), () => Select(selected), () => use?.Invoke(id), () => UnityEngine.Object.Destroy(go));
            };
            return go;
        }

        // docs/app/battle-skills.md#phím-trong-hộp-kỹ-năng
        /// <summary>Phím của hộp kỹ năng như <c>com.g.e.sqz.keyDown</c>: mũi tên đổi ô chọn, Enter hay Space dùng kỹ năng đang chọn.
        /// Không nhận khi đang gõ ô chữ.</summary>
        sealed class SkillDialogKeys : MonoBehaviour
        {
            public Action<SkillGridMove> Move;
            public Action Use;

            void Update()
            {
                if (Games.Controls.GameInput.Typing) return;
                foreach ((KeyCode key, SkillGridMove move) in GameInputSpec.SkillMoves)
                    if (Input.GetKeyDown(key))
                    {
                        Move?.Invoke(move);
                        return;
                    }
                foreach (KeyCode key in GameInputSpec.SkillUse)
                    if (Input.GetKeyDown(key))
                    {
                        Use?.Invoke();
                        return;
                    }
            }
        }

        // docs/app/checklist/05-skill-select-logic.md#đối-chiếu-codex-bước-3
        internal static void Press(bool same, bool enough, Action select, Action use, Action close)
        {
            if (!same)
            {
                select();
                return;
            }
            if (!enough) return;
            use();
            close();
        }
    }
}
