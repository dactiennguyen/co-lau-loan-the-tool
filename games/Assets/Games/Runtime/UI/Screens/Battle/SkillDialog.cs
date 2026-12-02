using System;
using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Skills;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using D = Games.Core.Specs.BattleSkillSpec.Dialog;
using K = Games.Core.Specs.BattleSkillSpec;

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
            Hu.Click(block, () => UnityEngine.Object.Destroy(go));

            float w = D.PaneW + 2 * K.Open.DialogPad, h = D.PaneH + K.Open.DialogTop + K.Open.DialogPad;
            float x = (HudStageSpec.Width - w) / 2, y = (HudStageSpec.Height - h) / 2;
            Image frame = Hu.Nine(block.transform, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, x, y, w, h, Edge.C);
            Hu.Click(frame, () => { });
            float c = HudFrameSpec.Corner.Size;
            Hu.Img(block.transform, "TL", HudFrameSpec.Corner.TL, x, y, c, c, Edge.C);
            Hu.Img(block.transform, "TR", HudFrameSpec.Corner.TR, x + w - c, y, c, c, Edge.C);
            Hu.Img(block.transform, "BL", HudFrameSpec.Corner.BL, x, y + h - c, c, c, Edge.C);
            Hu.Img(block.transform, "BR", HudFrameSpec.Corner.BR, x + w - c, y + h - c, c, c, Edge.C);
            float plateX = x + (w - HudFrameSpec.Dialog.PlateW) / 2, plateY = y + HudFrameSpec.Dialog.PlateTop;
            Hu.Nine(block.transform, "Plate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, plateX, plateY, HudFrameSpec.Dialog.PlateW, HudFrameSpec.Dialog.PlateH, Edge.C);
            Hu.Txt(block.transform, "Title", D.Title, D.NameFont, Color.white, true, TextAnchor.MiddleCenter, plateX, plateY, HudFrameSpec.Dialog.PlateW,
                HudFrameSpec.Dialog.PlateH, Edge.C, 0.5f, Color.black);
            Image close = Hu.Img(block.transform, "Close", HudFrameSpec.Dialog.Close, x + w - HudFrameSpec.Dialog.CloseSize, y, HudFrameSpec.Dialog.CloseSize,
                HudFrameSpec.Dialog.CloseSize, Edge.C);
            Hu.Click(close, () => UnityEngine.Object.Destroy(go));

            RectTransform view = Hu.Node(block.transform, "Pane", x + K.Open.DialogPad, y + K.Open.DialogTop, D.PaneW, D.PaneH, Edge.C);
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

            int columns = Math.Max(1, Math.Min(D.MaxColumns, learned.Count));
            float gridW = D.Pitch * columns - (D.Pitch - D.Cell);
            float gx = (D.PaneW - gridW) / 2, gy = 0;
            int rows = (learned.Count + columns - 1) / columns;
            pane.sizeDelta = new Vector2(0, Mathf.Max(D.PaneH, D.Pitch * rows + D.ExtraHeight) * HudStageSpec.Scale);
            float textY = gy + D.Pitch * rows + K.Open.NameGap;
            Text name = Hu.Txt(pane, "Name", "", D.NameFont, UiColor.Of(D.NameColor), false, TextAnchor.UpperLeft, 0, textY, D.PaneW, K.Open.LineH);
            Text cost = Hu.Txt(pane, "Cost", "", D.InfoFont, UiColor.Of(D.InfoColor), false, TextAnchor.UpperLeft, 0, textY + K.Open.LineH, D.PaneW, K.Open.LineH);
            float descY = textY + 2 * K.Open.LineH;
            Text desc = Hu.Para(pane, "Description", "", D.DescFont, UiColor.Of(D.DescColor), false, TextAnchor.UpperLeft, 0, descY, D.PaneW,
                Mathf.Max(K.Open.LineH, pane.sizeDelta.y / HudStageSpec.Scale - descY));
            Image focus = Hu.Img(pane, "Focus", "", 0, 0, D.Pitch, D.Pitch);
            focus.sprite = Bu.Art != null ? Bu.Art.Get(D.Focus) : null;
            focus.color = Color.white;
            int selected = -1;

            void Select(int i)
            {
                selected = i;
                int id = learned[i];
                name.text = K.Name(id);
                cost.text = D.CostPrefix + K.Cost(id) / K.ManaPerStep + D.CostSuffix;
                desc.text = tree != null ? tree.Description(id, player.SkillLevel(id)) : "";
                Hu.Put(focus.rectTransform, gx + i % columns * D.Pitch - (D.Pitch - D.Cell) / 2f, gy + i / columns * D.Pitch - (D.Pitch - D.Cell) / 2f, D.Pitch, D.Pitch);
            }

            for (int i = 0; i < learned.Count; i++)
            {
                int k = i, id = learned[i];
                bool grey = player.Mana < K.Cost(id);
                string key = D.IconPrefix + K.Element(id) + (grey ? D.GreySuffix : "");
                Image icon = Hu.Img(pane, "Skill " + id, "", gx + i % columns * D.Pitch, gy + i / columns * D.Pitch, D.Cell, D.Cell);
                icon.sprite = Bu.Art != null ? Bu.Art.Cell(key, D.Strip, 1, K.Index(id) % D.Strip, 0) : null;
                icon.color = icon.sprite != null ? Color.white : HudColorSpec.MissingSprite;
                Hu.Click(icon, () => Press(selected == k, player.Mana >= K.Cost(id), () => Select(k), () => use?.Invoke(id), () => UnityEngine.Object.Destroy(go)));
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
