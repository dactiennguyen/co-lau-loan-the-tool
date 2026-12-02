import Image from "next/image";

/** Huy hiệu (khung Codex vẽ) với chữ 英 (anh trong "anh hùng") ở giữa. */
export function Emblem({ size, className = "", preload = false }: { size: number; className?: string; preload?: boolean }) {
  return (
    <span className={`emblem ${className}`} style={{ width: size, height: size }} aria-hidden>
      <Image src="/art/emblem.png" alt="" width={size} height={size} preload={preload} />
      <span className="emblem-glyph" style={{ fontSize: size * 0.42 }}>
        英
      </span>
    </span>
  );
}
