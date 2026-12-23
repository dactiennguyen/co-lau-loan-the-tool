import type { ElementKey } from "@/lib/game";

/** Biểu tượng ngọn lửa / tia sét / giọt nước, để tên hệ không chỉ dựa vào màu. */
export function ElementIcon({ kind }: { kind: ElementKey }) {
  const path = {
    fire: "M12 2c1 3.5 5 6 5 11a5 5 0 0 1-10 0c0-2.2 1.2-3.6 2.4-4.8C10.6 7 12 5.5 12 2Zm0 11c-1.4 1.3-2 2.3-2 3.4a2 2 0 0 0 4 0c0-1.1-.6-2.1-2-3.4Z",
    thunder: "M13.5 2 5 13.5h5.5L9 22l9-12h-5.6L13.5 2Z",
    water: "M12 2.5c3.6 4.6 6.5 8.4 6.5 12a6.5 6.5 0 0 1-13 0c0-3.6 2.9-7.4 6.5-12Zm-3 12.2c.2 1.9 1.4 3.2 3.2 3.5l.3-1.6c-1-.2-1.8-1-1.9-2.1L9 14.7Z",
  }[kind];
  return (
    <span className="element-icon" aria-hidden>
      <svg viewBox="0 0 24 24" width="30" height="30" fill="currentColor">
        <path d={path} />
      </svg>
    </span>
  );
}
