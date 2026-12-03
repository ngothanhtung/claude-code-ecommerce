import type { Metadata } from "next";
import { publicGet, storeApi } from "@/lib/api";
import { getT } from "@/lib/server-i18n";
import type { Country, SavedAddress } from "@/lib/types";
import { AddressBook } from "./address-book";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Sổ địa chỉ"), robots: { index: false } };
}

export default async function AddressesPage() {
  const [addresses, countries] = await Promise.all([storeApi<SavedAddress[]>("/me/addresses"), publicGet<Country[]>("/countries", {}, 3600)]);
  return <AddressBook addresses={addresses} countries={countries} />;
}
