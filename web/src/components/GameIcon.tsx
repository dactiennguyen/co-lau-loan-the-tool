import Image from "next/image";

/** Bo góc như icon iOS (22,37% cạnh); ảnh cũng đã bo sẵn góc trong suốt. */
const RADIUS = "22.37%";

/** Icon của game (bản gốc design/app-icon/app-icon-1024.png), bo góc như icon ứng dụng. */
export function GameIcon({ size, className = "", preload = false }: { size: number; className?: string; preload?: boolean }) {
  return (
    <span
      className={`game-icon ${className}`}
      style={{ width: size, height: size, borderRadius: RADIUS, overflow: "hidden", display: "inline-block", flex: "none" }}
      aria-hidden
    >
      <Image
        src="/art/game-icon.png"
        alt=""
        width={size}
        height={size}
        sizes={`${size}px`}
        preload={preload}
        style={{ display: "block", width: "100%", height: "100%", borderRadius: RADIUS }}
      />
    </span>
  );
}
