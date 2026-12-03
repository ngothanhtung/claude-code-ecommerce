"use client";

import { Loader2, Trash2 } from "lucide-react";
import { useTransition } from "react";
import { removeFromWishList } from "@/app/actions/wishlist";
import { useT } from "@/components/i18n-provider";

export function WishListActions({ productId }: { productId: number }) {
  const t = useT();
  const [pending, start] = useTransition();

  return (
    <button
      type="button"
      className="mt-2 flex items-center gap-1.5 text-xs text-muted hover:text-danger"
      disabled={pending}
      onClick={() => start(async () => void (await removeFromWishList(productId)))}
    >
      {pending ? <Loader2 className="size-3.5 animate-spin" /> : <Trash2 className="size-3.5" />} {t("Bỏ khỏi danh sách")}
    </button>
  );
}
