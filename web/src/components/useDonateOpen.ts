"use client";

import { useEffect, useState } from "react";
import { donateOpen, loadDonateConfig } from "@/lib/donate";

/** Donate đang mở không (`null` khi chưa biết): nút Donate chỉ hiện khi mở, trang tĩnh vẽ lúc đầu như đang tắt. */
export function useDonateOpen(): boolean | null {
  const [open, setOpen] = useState<boolean | null>(null);
  useEffect(() => {
    let live = true;
    void loadDonateConfig().then((c) => {
      if (live) setOpen(donateOpen(c));
    });
    return () => {
      live = false;
    };
  }, []);
  return open;
}
