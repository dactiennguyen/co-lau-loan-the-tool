using System;
using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Skills;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using SkillDialogSpec = Games.Core.Specs.BattleSkillSpec.Dialog;
using Games.Core.Specs;

namespace Games.UI.Screens
{
    static class SkillDialog
    {
        public static GameObject Open(Transform parent, Fighter player, SkillTree tree, Func<int, bool> use)
        {
            var learned = new List<int>();
            foreach (int id in player.Skills) if (id > 0) learned.Add(id);
            Transform overlay = UiKit.Overlay(parent);
            Image block = UiKit.Image("Skill Dialog", overlay, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            HudUi.Click(block, () => UnityEngine.Object.Destroy(go));

            BattleDialogLayout.Boxed box = BattleDialogLayout.Box(SkillDialogSpec.PaneW, SkillDialogSpec.PaneH);
            BagDialog.Shell(block.transform, SkillDialogSpec.Title, box, () => UnityEngine.Object.Destroy(go));
            RectTransform view = HudUi.Node(block.transform, "Pane", box.Pane.x, box.Pane.y, SkillDialogSpec.PaneW, SkillDialogSpec.PaneH, Edge.C);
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
            float gx = (SkillDialogSpec.PaneW - gridW) / 2, gy = 0;
            int rows = (learned.Count + columns - 1) / columns;
            pane.sizeDelta = new Vector2(0, Mathf.Max(SkillDialogSpec.PaneH, SkillDialogSpec.Pitch * rows + SkillDialogSpec.ExtraHeight) * HudStageSpec.Scale);
            float textY = gy + SkillDialogSpec.Pitch * rows + BattleSkillSpec.Open.NameGap;
            Text name = HudUi.Txt(pane, "Name", "", SkillDialogSpec.NameFont, UiColor.Of(SkillDialogSpec.NameColor), false, TextAnchor.UpperLeft, 0, textY, SkillDialogSpec.PaneW, BattleSkillSpec.Open.LineH);
            Text cost = HudUi.Txt(pane, "Cost", "", SkillDialogSpec.InfoFont, UiColor.Of(SkillDialogSpec.InfoColor), false, TextAnchor.UpperLeft, 0, textY + BattleSkillSpec.Open.LineH, SkillDialogSpec.PaneW, BattleSkillSpec.Open.LineH);
            float descY = textY + 2 * BattleSkillSpec.Open.LineH;
            Text desc = HudUi.Para(pane, "Description", "", SkillDialogSpec.DescFont, UiColor.Of(SkillDialogSpec.DescColor), false, TextAnchor.UpperLeft, 0, descY, SkillDialogSpec.PaneW,
                Mathf.Max(BattleSkillSpec.Open.LineH, pane.sizeDelta.y / HudStageSpec.Scale - descY));
            Image focus = HudUi.Img(pane, "Focus", "", 0, 0, SkillDialogSpec.Pitch, SkillDialogSpec.Pitch);
            focus.sprite = BattleUi.Art != null ? BattleUi.Art.Get(SkillDialogSpec.Focus) : null;
            focus.color = Color.white;
            int selected = -1;

            void Select(int i)
            {
                selected = i;
                int id = learned[i];
                name.text = BattleSkillSpec.Name(id);
                cost.text = SkillDialogSpec.CostPrefix + BattleSkillSpec.Cost(id) / BattleSkillSpec.ManaPerStep + SkillDialogSpec.CostSuffix;
                desc.text = tree != null ? tree.Description(id, player.SkillLevel(id)) : "";
                HudUi.Put(focus.rectTransform, gx + i % columns * SkillDialogSpec.Pitch - (SkillDialogSpec.Pitch - SkillDialogSpec.Cell) / 2f, gy + i / columns * SkillDialogSpec.Pitch - (SkillDialogSpec.Pitch - SkillDialogSpec.Cell) / 2f, SkillDialogSpec.Pitch, SkillDialogSpec.Pitch);
            }

            for (int i = 0; i < learned.Count; i++)
            {
                int k = i, id = learned[i];
                bool grey = player.Mana < BattleSkillSpec.Cost(id);
                string key = SkillDialogSpec.IconPrefix + BattleSkillSpec.Element(id) + (grey ? SkillDialogSpec.GreySuffix : "");
                Image icon = HudUi.Img(pane, "Skill " + id, "", gx + i % columns * SkillDialogSpec.Pitch, gy + i / columns * SkillDialogSpec.Pitch, SkillDialogSpec.Cell, SkillDialogSpec.Cell);
                icon.sprite = BattleUi.Art != null ? BattleUi.Art.Cell(key, SkillDialogSpec.Strip, 1, BattleSkillSpec.Index(id) % SkillDialogSpec.Strip, 0) : null;
                icon.color = icon.sprite != null ? Color.white : HudColorSpec.MissingSprite;
                HudUi.Click(icon, () => Press(selected == k, player.Mana >= BattleSkillSpec.Cost(id), () => Select(k), () => use?.Invoke(id), () => UnityEngine.Object.Destroy(go)));
            }
            focus.transform.SetAsLastSibling();
            if (learned.Count > 0) Select(0);
            else focus.enabled = false;
            return go;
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
