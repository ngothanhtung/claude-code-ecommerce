"use client";

import { MapPin, Pencil, Plus, Star, Trash2 } from "lucide-react";
import { useState, useTransition } from "react";
import { deleteAddress, saveAddress, setDefaultAddress } from "@/app/actions/account";
import { AddressFields, emptyAddress, isAddressComplete, type AddressDraft } from "@/components/address-fields";
import { SubmitButton } from "@/components/form-bits";
import { useT } from "@/components/i18n-provider";
import { addressLine } from "@/lib/format";
import type { Country, SavedAddress } from "@/lib/types";

function toDraft(a: SavedAddress): AddressDraft {
  return {
    contactName: a.contactName ?? "",
    phone: a.phone ?? "",
    addressLine1: a.addressLine1 ?? "",
    addressLine2: a.addressLine2 ?? "",
    countryId: a.countryId,
    stateOrProvinceId: a.stateOrProvinceId,
    districtId: a.districtId,
    city: a.city ?? "",
    zipCode: a.zipCode ?? "",
  };
}

export function AddressBook({ addresses, countries }: { addresses: SavedAddress[]; countries: Country[] }) {
  const t = useT();
  const [editing, setEditing] = useState<{ id: number | null; draft: AddressDraft } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [pending, start] = useTransition();

  const run = (fn: () => Promise<{ ok: boolean; error?: string }>, after?: () => void) =>
    start(async () => {
      setError(null);
      const result = await fn();
      if (result.ok) after?.();
      else setError(result.error ?? null);
    });

  return (
    <section>
      <div className="mb-6 flex items-center justify-between">
        <h2 className="font-sans text-lg font-semibold">{t("Sổ địa chỉ")}</h2>
        {!editing && (
          <button type="button" className="btn-outline" onClick={() => setEditing({ id: null, draft: emptyAddress(countries) })}>
            <Plus className="size-4" /> {t("Thêm địa chỉ")}
          </button>
        )}
      </div>

      {error && <p className="alert-error mb-4">{error}</p>}

      {editing && (
        <form
          className="card mb-6 p-6"
          onSubmit={(e) => {
            e.preventDefault();
            const draft = editing.draft;
            if (!isAddressComplete(draft, countries)) {
              setError(t("Vui lòng nhập đầy đủ địa chỉ."));
              return;
            }
            run(() => saveAddress(editing.id, draft), () => setEditing(null));
          }}
        >
          <h3 className="mb-5 font-sans text-base font-semibold">{editing.id ? t("Sửa địa chỉ") : t("Địa chỉ mới")}</h3>
          <AddressFields value={editing.draft} onChange={(draft) => setEditing({ ...editing, draft })} countries={countries} />
          <div className="mt-6 flex gap-3">
            <SubmitButton pending={pending}>{t("Lưu địa chỉ")}</SubmitButton>
            <button type="button" className="btn-ghost" onClick={() => setEditing(null)}>
              {t("Huỷ")}
            </button>
          </div>
        </form>
      )}

      {addresses.length === 0 && !editing ? (
        <div className="card flex flex-col items-center gap-3 px-6 py-16 text-center text-muted">
          <MapPin className="size-10 text-stone-300" />
          <p>{t("Bạn chưa lưu địa chỉ nào.")}</p>
        </div>
      ) : (
        <ul className={`grid gap-4 sm:grid-cols-2 ${pending ? "opacity-60" : ""}`}>
          {addresses.map((a) => (
            <li key={a.id} className={`card flex flex-col p-5 text-sm ${a.isDefaultShipping ? "border-brand" : ""}`}>
              <p className="flex items-center gap-2 font-medium">
                {a.contactName}
                {a.isDefaultShipping && <span className="rounded-full bg-brand-soft px-2 py-0.5 text-xs text-brand">{t("Mặc định")}</span>}
              </p>
              <p className="mt-1 text-muted">{a.phone}</p>
              <p className="mt-1 text-muted">{addressLine(a)}</p>
              <div className="mt-4 flex flex-wrap gap-1 border-t border-line pt-3">
                <button type="button" className="btn-ghost px-2 py-1.5 text-xs" onClick={() => setEditing({ id: a.id, draft: toDraft(a) })}>
                  <Pencil className="size-3.5" /> {t("Sửa")}
                </button>
                {!a.isDefaultShipping && (
                  <button type="button" className="btn-ghost px-2 py-1.5 text-xs" onClick={() => run(() => setDefaultAddress(a.id))}>
                    <Star className="size-3.5" /> {t("Đặt mặc định")}
                  </button>
                )}
                <button
                  type="button"
                  className="btn-ghost px-2 py-1.5 text-xs text-danger"
                  onClick={() => {
                    if (confirm(t("Xoá địa chỉ này?"))) run(() => deleteAddress(a.id));
                  }}
                >
                  <Trash2 className="size-3.5" /> {t("Xoá")}
                </button>
              </div>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
