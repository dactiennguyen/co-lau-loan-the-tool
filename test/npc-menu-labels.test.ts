import assert from "node:assert/strict";
import { existsSync, readFileSync } from "node:fs";
import { test } from "node:test";

/** Nút của hộp thoại NPC (`[[npc.menu]]` trong world.toml) ↔ icon của app (`ServerTextSpec.NpcMenu.Icons`): docs/rules/npc-menu.md#hộp-thoại-của-app. */
const root = new URL("..", import.meta.url);
const read = (path: string) => readFileSync(new URL(path, root), "utf8");

test("mỗi nút của hộp thoại NPC có icon trong app", () => {
  const labels = [...read("game-server/data/world.toml").matchAll(/^\[\[npc(?:\.menu)+\]\]\s*\nlabel = "((?:[^"\\]|\\.)*)"/gm)].map((m) => m[1].replaceAll("\\n", " "));
  assert.ok(labels.length > 40, `chỉ đọc được ${labels.length} nút`);

  const spec = read("games/Assets/Games/Core/Text/ServerTextSpec.cs");
  const icons = new Map([...spec.slice(spec.indexOf("> Icons")).matchAll(/\["([^"]+)"\] = "((?:ui|unclassified|items)\/[^"]+)"/g)].map((m) => [m[1], m[2]]));
  const missing = [...new Set(labels)].filter((l) => l !== "Đóng" && !l.startsWith("Rời ") && !icons.has(l));
  assert.deepEqual(missing, [], "thêm icon vào ServerTextSpec.NpcMenu.Icons");

  const art = read("games/Assets/Games/Content/HudArt.asset");
  // Icon món (items/iN) app tự nạp theo số khi HudArt không có.
  const lost = [...new Set(icons.values())].filter((key) => (!key.startsWith("items/") && !art.includes(`key: ${key}\n`)) || !existsSync(new URL(`games/Assets/GameAssets/${key}.png`, root)));
  assert.deepEqual(lost, [], "icon không có trong HudArt.asset hay GameAssets");
});
