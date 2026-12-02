import type { CSSProperties } from "react";
import type { MobSheet } from "@/lib/game";

/**
 * Chạy dải khung quái bằng CSS: nền rộng `frames × 100%`, dời theo phần trăm với steps(). Tắt chuyển động
 * (prefers-reduced-motion) thì đứng ở khung đầu.
 */
export function MobSprite({ sheet, height, fps = 8, label }: { sheet: MobSheet; height: number; fps?: number; label: string }) {
  const width = Math.round((height * sheet.cellW) / sheet.cellH);
  const style = {
    width,
    height,
    backgroundImage: `url(${sheet.src})`,
    backgroundSize: `${sheet.frames * 100}% 100%`,
    "--sprite-steps": sheet.frames,
    "--sprite-time": `${sheet.frames / fps}s`,
  } as CSSProperties;
  return <div role="img" aria-label={label} className="mob-sprite" style={style} />;
}
