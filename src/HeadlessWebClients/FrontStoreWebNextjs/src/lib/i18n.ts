// UI strings: Vietnamese text is the key (t("Giỏ hàng")), other languages map it in src/locales/<lang>.ts.
// Content (products, categories, pages…) comes already translated by FrontStoreApi.
import en from "@/locales/en";

export type Lang = "vi" | "en";
export type Translate = (key: string, ...args: (string | number)[]) => string;

const dictionaries: Record<Lang, Record<string, string> | null> = { vi: null, en };

/** UI language for a store culture: Vietnamese for vi-*, English for everything else. */
export function langOf(culture: string): Lang {
  return culture.toLowerCase().startsWith("vi") ? "vi" : "en";
}

export function translator(lang: Lang): Translate {
  const dict = dictionaries[lang];
  return (key, ...args) => {
    const text = dict?.[key] ?? key;
    return args.length ? text.replace(/\{(\d+)\}/g, (m, i) => String(args[Number(i)] ?? m)) : text;
  };
}
